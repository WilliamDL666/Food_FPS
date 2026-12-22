using UnityEngine;
using System.Collections.Generic;

namespace NeonSiege
{
    // 固定店铺依街段剔除。只在同一块实墙完全遮住物件包围盒的四角与最高点时跳过渲染。
    // 不会改变物理形状、可交互状态、地图标记或活动角色。
    internal sealed class TwinView:MonoBehaviour
    {
        struct Part
        {
            public MeshRenderer renderer;
            public float x,z,rx,rz,top;
        }
        struct ScreenWall
        {
            public float x,z,dx,dz,h;
        }
        struct Plane
        {
            public float ax,az,bx,bz,det,dx,dz,slope;
        }

        Part[] parts;
        ScreenWall[] walls;
        Plane[] planes;
        Vector3 previous;
        bool prepared,overhead;
        internal int Count=>parts!=null?parts.Length:0;
        internal int Hidden { get; private set; }

        internal void Bind(TwinWard.Layout layout,float[] heights,List<MeshRenderer> models)
        {
            var fixedParts=new List<Part>();
            foreach(var item in models)
            {
                var b=item.bounds;
                if(b.size.sqrMagnitude>.001f && b.extents.x<29 && b.extents.z<29)
                    fixedParts.Add(new Part{renderer=item,x=b.center.x,z=b.center.z,rx=b.extents.x+.13f,rz=b.extents.z+.13f,top=b.max.y+.19f});
            }
            parts=fixedParts.ToArray();
            var list=new List<ScreenWall>();
            for(int r=0;r<layout.rings.Length;r++)
            {
                var ring=layout.rings[r].ids;
                for(int i=0;i<ring.Length;i++)
                {
                    if(r==0 && layout.openings[i]!=0)continue;
                    Vector2 a=layout.vertices[ring[i]], delta=layout.vertices[ring[(i+1)%ring.Length]]-a;
                    if(delta.sqrMagnitude<3.24f)continue;
                    list.Add(new ScreenWall{x=a.x,z=a.y,dx=delta.x,dz=delta.y,h=heights[r]-.48f});
                }
            }
            walls=list.ToArray();
            planes=new Plane[walls.Length];
        }
        void OnEnable(){prepared=false;Camera.onPreCull+=Apply;}
        void OnDisable(){Camera.onPreCull-=Apply;Restore();}
        void Restore()
        {
            if(parts!=null)foreach(var p in parts)if(p.renderer)p.renderer.forceRenderingOff=false;
            Hidden=0;prepared=false;
        }
        public void Apply(Camera cam)
        {
            if(!cam || parts==null || cam.cameraType!=CameraType.Game)return;
            var c=cam.transform.position;
            bool high=cam.orthographic || c.y>=5.5f || c.y<.05f;
            if(high){if(!overhead)Restore();overhead=true;return;}
            overhead=false;
            if(prepared && (c-previous).sqrMagnitude<.0025f)return;
            previous=c;prepared=true;
            int n=0;
            foreach(var wall in walls)
            {
                float ax=wall.x-c.x,az=wall.z-c.z;
                float bx=ax+wall.dx,bz=az+wall.dz;
                float det=ax*bz-az*bx;
                // 场地多边形都按沿边左侧是街面的顺序存储。
                if(det<.25f || wall.h<=c.y)continue;
                planes[n++]=new Plane{ax=ax,az=az,bx=bx,bz=bz,dx=wall.dx,dz=wall.dz,det=det,slope=(wall.h-c.y)/det};
            }
            int hidden=0;
            foreach(var part in parts)
            {
                float x=part.x-c.x,z=part.z-c.z;
                bool behind=false;
                if(x*x+z*z>225f)
                {
                    for(int i=0;i<n;i++)
                    {
                        ref var v=ref planes[i];
                        float side=x*v.dz-z*v.dx-Mathf.Abs(v.dz)*part.rx-Mathf.Abs(v.dx)*part.rz;
                        if(side<=v.det || part.top-c.y>=v.slope*side)continue;
                        if(v.ax*z-v.az*x<=Mathf.Abs(v.ax)*part.rz+Mathf.Abs(v.az)*part.rx)continue;
                        if(x*v.bz-z*v.bx<=Mathf.Abs(v.bz)*part.rx+Mathf.Abs(v.bx)*part.rz)continue;
                        behind=true;break;
                    }
                }
                if(part.renderer.forceRenderingOff!=behind)part.renderer.forceRenderingOff=behind;
                if(behind)hidden++;
            }
            Hidden=hidden;
        }
    }
}
