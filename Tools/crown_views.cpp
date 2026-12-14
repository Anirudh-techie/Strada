// Offline orthographic conifer rasterizer. Positions, UV and leaf exposure are
// exactly the buffers consumed by the near-tree pass. No rendering DLL at runtime.
#include <algorithm>
#include <cmath>
#include <cstdint>
#include <vector>
using namespace std;
struct V {float x,y,z;};
struct UV {float x,y;};
struct Plane {
    int n,nt;
    const V *p,*norm;
    const UV *uv;
    const int *idx;
};
struct Point { float x,y,z; };
struct Sample {float z=-10,r=0,g=0,b=0,nx=0,ny=0,nz=0;};
static float color(float t){return t<.04045f?t/12.92f:powf((t+.055f)/1.055f,2.4f);}
static unsigned char pack(float x){return (unsigned char)clamp(int(.5f+255*x),0,255);}
static float norm(float x,float y,float z){return sqrtf(x*x+y*y+z*z);}
extern "C" __declspec(dllexport) void bake(const Plane* mesh, const unsigned char* needles, int resolution, float height, float radians, int w,int h,unsigned char* out){
    float sn=sinf(radians),cs=cosf(radians);
    const int width=w*2,rows=h*2;
    vector<Sample> samples(width*rows);
    for(int lod=0;lod<2;lod++){
        auto &m=mesh[lod];
        vector<Point> points(m.n);
        for(int i=0;i<m.n;i++){
            V p=m.p[i];
            points[i]={width*(.5f+(p.x*cs-p.z*sn)/(.78f*height))-.5f,
                    rows*((1.025f-p.y/height)/1.05f)-.5f,(p.x*sn+p.z*cs)/height};
        }
        for(int t=0;t<m.nt;t+=3){
            int i=m.idx[t],j=m.idx[t+1],k=m.idx[t+2];
            auto a=points[i],b=points[j],c=points[k];
            float det=(b.y-c.y)*(a.x-c.x)+(c.x-b.x)*(a.y-c.y);
            if(fabs(det)<.00001f)continue;
            int x0=max(0,(int)ceilf(min({a.x,b.x,c.x}))),x1=min(width-1,(int)floorf(max({a.x,b.x,c.x})));
            int y0=max(0,(int)ceilf(min({a.y,b.y,c.y}))),y1=min(rows-1,(int)floorf(max({a.y,b.y,c.y})));
            for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++){
                float u=((b.y-c.y)*(x-c.x)+(c.x-b.x)*(y-c.y))/det;
                float v=((c.y-a.y)*(x-c.x)+(a.x-c.x)*(y-c.y))/det;
                float q=1-u-v;
                if(min({u,v,q})<-.00001f)continue;
                float z=u*a.z+v*b.z+q*c.z;
                auto &s=samples[x+y*width];
                if(z<=s.z)continue;
                auto interp=[&](float l,float r,float a0){return l*u+r*v+a0*q;};
                auto A=m.norm[i],B=m.norm[j],C=m.norm[k];
                float nx=interp(A.x,B.x,C.x), ny=interp(A.y,B.y,C.y), nz=interp(A.z,B.z,C.z);
                float len=max(.00001f,norm(nx,ny,nz));
                if(lod){
                    int tx=clamp(int(interp(m.uv[i].x,m.uv[j].x,m.uv[k].x)*resolution),0,resolution-1);
                    int ty=clamp(int(interp(m.uv[i].y,m.uv[j].y,m.uv[k].y)*resolution),0,resolution-1);
                    auto leaf=needles+4*(tx+resolution*ty);
                    if(leaf[3]<53)continue;
                    float f=clamp((height*(1.025f-1.05f*(y+.5f)/rows)-1)/16,0.f,1.f);
                    f=.37f+f*f*(3-2*f)*.35f+.69f*len;
                    s.r=color(leaf[0]/255.f)*f*.531f;s.g=color(leaf[1]/255.f)*f*.622f;s.b=color(leaf[2]/255.f)*f*.509f;
                }else{
                    float grain=.9f+.1f*sin(x*1.951f+y*.24f);
                    s.r=.065f*grain;s.g=.047f*grain;s.b=.032f*grain;
                }
                s.nx=nx/len;s.ny=ny/len;s.nz=nz/len;s.z=z;
            }
        }
    }
    // Premultiply coverage so that colour, depth and normals survive filtered
    // silhouettes and hardware mip generation without black fringes.
    for(int y=0;y<h;y++)for(int x=0;x<w;x++){
        V col{},n{};
        float z=0,coverage=0;
        for(int j=0;j<2;j++)for(int i=0;i<2;i++){
            auto &s=samples[x*2+i+(2*y+j)*width];
            if(s.z< -1)continue;
            coverage+=.25f;z+=.25f*s.z;
            col.x+=s.r;col.y+=s.g;col.z+=s.b;
            n.x+=s.nx;n.y+=s.ny;n.z+=s.nz;
        }
        // Store square root of linear colour, followed by local normal and
        // depth. A second plane supplies a continuous viewing direction.
        if(coverage>0){
            int id=(y*w+x)*4;
            float f=.5f*sqrtf(coverage);
            out[id]=pack(sqrtf(col.x)*f);out[id+1]=pack(sqrtf(col.y)*f);out[id+2]=pack(sqrtf(col.z)*f);
            out[id+3]=pack(coverage);
            id+=w*h*4;
            float t=.5f*coverage/max(.01f,norm(n.x,n.y,n.z));
            out[id]=pack(.5f*coverage+t*n.x);out[id+1]=pack(.5f*coverage+t*n.y);out[id+2]=pack(.5f*coverage+t*n.z);
            out[id+3]=pack(.5f*coverage+z);
        }
    }
}
