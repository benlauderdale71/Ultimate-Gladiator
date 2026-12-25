// Isolated Direct3D 11 post-processing comparison. Reads the compiled
// production shaders, original frame colours, and a repeatable depth ramp.
// This test never measures simulation, character rendering or presentation.
#include <d3d11.h>
#include <d3dcompiler.h>
#include <wrl/client.h>
#include <vector>
#include <algorithm>
#include <fstream>
#include <cstdio>
#include <cmath>
#include <stdexcept>
#include <string>
using Microsoft::WRL::ComPtr;
using namespace std;
constexpr int W=3840, H=2160, N=W*H;
void valid(HRESULT hr){if(FAILED(hr))throw runtime_error("D3D11 error "+to_string(hr));}
vector<unsigned char> bytes(const char* path){
    ifstream f(path,ios::binary|ios::ate);
    if(!f)throw runtime_error(path);
    vector<unsigned char> a(size_t(f.tellg()));f.seekg(0);
    if(!f.read((char*)a.data(),a.size()))throw runtime_error("Read failed");
    return a;
}
int main(int argc,char** argv)try{
    if(argc!=2)throw runtime_error("Pass a 3840 x 2160 RGBA source");
    auto frame=bytes(argv[1]);if(frame.size()!=4*N)throw runtime_error("Unexpected dimensions");
    ComPtr<ID3D11Device> d;
    ComPtr<ID3D11DeviceContext> c;
    valid(D3D11CreateDevice(nullptr,D3D_DRIVER_TYPE_HARDWARE,nullptr,0,nullptr,0,
         D3D11_SDK_VERSION,&d,nullptr,&c));
    ComPtr<ID3D11PixelShader> ps[2];
    for(int j=0;j<2;++j){
        auto data=bytes(j?"new.dxbc":"old.dxbc");
        valid(d->CreatePixelShader(data.data(),data.size(),nullptr,&ps[j]));
    }
    const char vsSource[]=
        "struct V{float4 p:SV_POSITION;float2 uv:TEXCOORD0;};"
        "V main(uint i:SV_VertexID){V o;o.uv=float2((i<<1)&2,i&2);"
        "o.p=float4(o.uv*float2(2,-2)+float2(-1,1),.1,1);return o;}";
    ComPtr<ID3DBlob> code;
    valid(D3DCompile(vsSource,sizeof(vsSource)-1,nullptr,nullptr,nullptr,"main","vs_5_0",0,0,&code,nullptr));
    ComPtr<ID3D11VertexShader> vs;
    valid(d->CreateVertexShader(code->GetBufferPointer(),code->GetBufferSize(),nullptr,&vs));
    c->VSSetShader(vs.Get(),nullptr,0);
    c->IASetPrimitiveTopology(D3D11_PRIMITIVE_TOPOLOGY_TRIANGLELIST);
    D3D11_VIEWPORT vp={0,0,W,H,0,1};c->RSSetViewports(1,&vp);
    auto tex=[&](DXGI_FORMAT fmt,UINT bind,const void* p=nullptr){
        ComPtr<ID3D11Texture2D> t;
        D3D11_TEXTURE2D_DESC td={W,H,1,1,fmt,{1,0},bind?D3D11_USAGE_DEFAULT:D3D11_USAGE_STAGING,
                              bind,bind?0u:UINT(D3D11_CPU_ACCESS_READ),0};
        D3D11_SUBRESOURCE_DATA sd={p,W*4,0};
        valid(d->CreateTexture2D(&td,p?&sd:nullptr,&t));return t;
    };
    auto rgba=DXGI_FORMAT_R8G8B8A8_UNORM;
    auto rt=tex(rgba,D3D11_BIND_RENDER_TARGET),read=tex(rgba,0);
    ComPtr<ID3D11RenderTargetView> target;
    valid(d->CreateRenderTargetView(rt.Get(),nullptr,&target));c->OMSetRenderTargets(1,target.GetAddressOf(),nullptr);
    auto input=tex(rgba,D3D11_BIND_SHADER_RESOURCE,frame.data());
    auto depth=tex(DXGI_FORMAT_R32_FLOAT,D3D11_BIND_SHADER_RESOURCE);
    ComPtr<ID3D11ShaderResourceView> maps[2];ComPtr<ID3D11SamplerState> sam[2];
    ComPtr<ID3D11Buffer> buf[2];
    for(UINT j=0;j<2;j++){
        valid(d->CreateShaderResourceView(j?input.Get():depth.Get(),nullptr,&maps[j]));
        c->PSSetShaderResources(j,1,maps[j].GetAddressOf());
        D3D11_SAMPLER_DESC ss={};
        ss.Filter=j?D3D11_FILTER_MIN_MAG_MIP_POINT:D3D11_FILTER_MIN_MAG_LINEAR_MIP_POINT;
        ss.AddressU=ss.AddressV=ss.AddressW=D3D11_TEXTURE_ADDRESS_CLAMP;
        ss.MaxAnisotropy=1;ss.ComparisonFunc=D3D11_COMPARISON_NEVER;
        valid(d->CreateSamplerState(&ss,&sam[j]));c->PSSetSamplers(j,1,sam[j].GetAddressOf());
        D3D11_BUFFER_DESC b={256,D3D11_USAGE_DEFAULT,D3D11_BIND_CONSTANT_BUFFER,0,0,0};
        valid(d->CreateBuffer(&b,nullptr,&buf[j]));c->PSSetConstantBuffers(j,1,buf[j].GetAddressOf());
    }
    ComPtr<ID3D11Query> start,end,clock;
    D3D11_QUERY_DESC q={D3D11_QUERY_TIMESTAMP,0};
    valid(d->CreateQuery(&q,&start));valid(d->CreateQuery(&q,&end));
    q.Query=D3D11_QUERY_TIMESTAMP_DISJOINT;valid(d->CreateQuery(&q,&clock));
    auto wait=[&](ID3D11Query* query,auto& r){
        HRESULT hr;
        do{hr=c->GetData(query,&r,sizeof(r),0);if(hr==S_FALSE)Sleep(1);}while(hr==S_FALSE);
        valid(hr);
    };
    for(int scene=0;scene<3;++scene){
        float globals[64]={},camera[64]={};
        globals[8]=1.f/W;globals[9]=1.f/H;globals[10]=W;globals[11]=H;
        globals[12]=scene==2?2.8f:4.f;globals[13]=scene==2?.44f:.94f;
        globals[14]=scene==2?13.f:7.f;globals[15]=scene==1?0:.053f;
        globals[16]=globals[17]=1.f;
        camera[30]=1.f/.055f-1.f/36;camera[31]=1.f/36;
        c->UpdateSubresource(buf[0].Get(),0,nullptr,globals,0,0);
        c->UpdateSubresource(buf[1].Get(),0,nullptr,camera,0,0);
        vector<float> field(N);
        for(int i=0;i<N;i++){
            float u=(i%W+.5f)/W,v=(i/W+.5f)/H;
            float z=scene==1?1.5f+7*u:1.7f+10.8f*(1-v);
            if(scene!=1 && (abs(u-.43f)<.056f||abs(u-.56f)<.042f)&&v>.24f&&v<.89f)z=globals[12];
            if(scene==2&&abs(v+.31f*u-.71f)<.009f)z=1.25f;
            field[i]=(1.f/z-camera[31])/camera[30];
        }
        c->UpdateSubresource(depth.Get(),0,nullptr,field.data(),4*W,0);
        vector<double> ms[2];
        constexpr int draws=12;
        for(int k=0;k<14;k++)for(int t=0;t<2;t++){
            int j=(k+t)&1;
            c->PSSetShader(ps[j].Get(),nullptr,0);
            c->Begin(clock.Get());c->End(start.Get());
            for(int i=0;i<draws;i++)c->Draw(3,0);
            c->End(end.Get());c->End(clock.Get());
            D3D11_QUERY_DATA_TIMESTAMP_DISJOINT freq;UINT64 a,b;
            wait(clock.Get(),freq);wait(start.Get(),a);wait(end.Get(),b);
            if(k>1&&!freq.Disjoint)ms[j].push_back((b-a)*1000./freq.Frequency/draws);
        }
        double median[2]={},error=0,sq=0,light=0;int peak=0,large=0,sharp=0;
        for(int j=0;j<2;j++){
            if(ms[j].size()<9)throw runtime_error("Insufficient timestamps");
            sort(ms[j].begin(),ms[j].end());median[j]=ms[j][ms[j].size()/2];
            c->PSSetShader(ps[j].Get(),nullptr,0);c->Draw(3,0);
            c->CopyResource(read.Get(),rt.Get());D3D11_MAPPED_SUBRESOURCE m;
            valid(c->Map(read.Get(),0,D3D11_MAP_READ,0,&m));
            for(int i=0;i<N;i++){
                auto row=(const unsigned char*)m.pData+(i/W)*m.RowPitch+(i%W)*4;
                int worst=0;
                for(int b=0;b<3;b++){
                    if(j==0){frame[4*i+b]=row[b];light+=row[b];continue;}
                    int delta=abs(int(row[b])-frame[4*i+b]);error+=delta;sq+=delta*delta;
                    worst=max(worst,delta);
                }
                peak=max(peak,worst);large+=worst>2;
                if(worst>0&&abs(1.f/(field[i]*camera[30]+camera[31])-globals[12])<globals[13])sharp++;
            }
            c->Unmap(read.Get(),0);
        }
        printf("scene=%d 4K baseline=%.4fms revised=%.4fms MAE=%.5f/255 PSNR=%.2f peak=%d pixels_gt2=%d focus_changed=%d\n",
            scene,median[0],median[1],error/(3*N),10*log10(255.*255*3*N/max(1.,sq)),peak,large,sharp);
        if(light<3.*N||sharp>0||error/(3*N)>.1)throw runtime_error("Filter image test failed");
    }
    return 0;
}catch(const exception& err){fprintf(stderr,"%s\n",err.what());return 1;}
