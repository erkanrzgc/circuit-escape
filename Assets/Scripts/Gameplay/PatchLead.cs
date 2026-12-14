using UnityEngine;
using UnityEngine.UI;

// A flexible insulated lead with a continuous highlight along its curved jacket.
public sealed class PatchLead : MaskableGraphic
{
    Vector2 source,tip;
    public void SetEnds(Vector2 from,Vector2 to)
    {
        if(source==from && tip==to) return;
        source=from; tip=to;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        const int steps=52;
        float length=Vector2.Distance(source,tip);
        float reach=Mathf.Min(length*.42f,196);
        Vector2 a=source+Vector2.right*reach,b=tip-Vector2.right*reach;
        Color dark=Color.Lerp(color,Color.black,.46f);
        Color sheen=Color.Lerp(color,Color.white,.52f);
        for(int i=0;i<=steps;i++)
        {
            float t=(float)i/steps,u=1-t;
            Vector2 p=u*u*u*source+3*u*u*t*a+3*u*t*t*b+t*t*t*tip;
            Vector2 tangent=3*u*u*(a-source)+6*u*t*(b-a)+3*t*t*(tip-b);
            float sag=Mathf.Min(32,length*.085f);
            p.y-=16*sag*t*t*u*u;
            tangent.y-=32*sag*t*u*(1-2*t);
            var normal=new Vector2(-tangent.y,tangent.x).normalized;
            int start=vh.currentVertCount;
            void Edge(float offset,Color tint) => vh.AddVert(p+normal*offset,tint,Vector2.zero);
            Edge(-11,new Color(0,0,0,0));
            Edge(-8,new Color(0,0,0,.8f));
            Edge(-6,Color.black);
            Edge(-5,dark);
            Edge(0,color);
            Edge(2,sheen);
            Edge(3,color);
            Edge(5,dark);
            Edge(6,Color.black);
            Edge(7,new Color(0,0,0,0));
            if(i==0) continue;
            for(int j=start;j<start+9;j++)
            {
                vh.AddTriangle(j-10,j-9,j);
                vh.AddTriangle(j,j-9,j+1);
            }
        }
    }
}
