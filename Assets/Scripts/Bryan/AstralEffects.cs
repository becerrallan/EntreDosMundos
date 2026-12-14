// Destellos y pétalos del menú — Autor: Bryan
using UnityEngine;
using UnityEngine.UI;

// Una sola malla de interfaz para el tejido, los pétalos y los destellos.
[RequireComponent(typeof(CanvasRenderer))]
public sealed class AstralEffects : MaskableGraphic
{
    static readonly Vector2[] stars={
        new(257,152),new(284,94),new(351,351),new(417,314),new(90,102),
        new(1273,307),new(1076,420),new(1484,420),new(1272,111),new(1464,312)
    };

    void Update() => SetVerticesDirty();

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        float t=Time.unscaledTime;
        Ribbon(mesh,t,1007,704,93,11,0);
        Ribbon(mesh,t,1008,699,119,16,1);
        for (int i=0;i<stars.Length;i++)
        {
            float phase=.5f+.5f*Mathf.Cos(t*2.1f+i*2.4f);
            float power=phase*phase*phase*phase;
            var p=stars[i];
            var c=new Color(1,.93f,.65f,power);
            float radius=6+power*(i==5?34:17);
            Diamond(mesh,p.x,p.y,2,radius,c);
            Diamond(mesh,p.x,p.y,radius*.8f,2,c);
            c.a*=.26f;
            Diamond(mesh,p.x,p.y,7,7,c);
        }
        for (int i=0;i<64;i++)
        {
            float age=Mathf.Repeat(t*(.065f+i%5*.011f)+i*.618f,1);
            float x=660+(i*197%968)+30*Mathf.Sin(age*5+i);
            float alpha=Mathf.Sin(age*Mathf.PI);
            if (i%5==0)
            {
                float y=age*920;
                Diamond(mesh,x+38*Mathf.Sin(i+age*8),y,2+5*Mathf.Abs(Mathf.Cos(i+t*2)),3,
                    new Color(1,.62f,.85f,alpha*.83f));
            }
            else
            {
                float y=870-age*800;
                var c=i%2==0?new Color(.32f,1,.86f,alpha):new Color(1,.83f,.43f,alpha);
                Diamond(mesh,x,y,2,3,c);
                c.a*=.16f;
                Diamond(mesh,x,y,6,6,c);
            }
        }
    }

    static void Ribbon(VertexHelper mesh,float t,float x,float y,float length,float width,int strand)
    {
        const int segments=32;
        for (int i=0;i<=segments;i++)
        {
            float f=i/(float)segments;
            float wave=Mathf.Sin(7*f-3*t+strand)*f*9+Mathf.Sin(12*f-4*t)*f*2;
            float top=y+f*(strand==0?34:17)+wave;
            float h=width*(1-.34f*f);
            int n=mesh.currentVertCount;
            float left=x-f*length;
            mesh.AddVert(new Vector3(left,-top),new Color32(255,172,36,255),Vector2.zero);
            mesh.AddVert(new Vector3(left,-top-h*.28f),new Color32(255,112,9,255),Vector2.zero);
            mesh.AddVert(new Vector3(left,-top-h),new Color32(169,49,6,255),Vector2.zero);
            if (i==0) continue;
            for (int j=n;j<n+2;j++)
            {
                mesh.AddTriangle(j-3,j,j+1);
                mesh.AddTriangle(j-3,j+1,j-2);
            }
        }
    }

    static void Diamond(VertexHelper mesh,float x,float y,float w,float h,Color32 color)
    {
        int n=mesh.currentVertCount;
        mesh.AddVert(new Vector3(x-w,-y),color,Vector2.zero);
        mesh.AddVert(new Vector3(x,-y+h),color,Vector2.zero);
        mesh.AddVert(new Vector3(x+w,-y),color,Vector2.zero);
        mesh.AddVert(new Vector3(x,-y-h),color,Vector2.zero);
        mesh.AddTriangle(n,n+1,n+2);
        mesh.AddTriangle(n,n+2,n+3);
    }
}
