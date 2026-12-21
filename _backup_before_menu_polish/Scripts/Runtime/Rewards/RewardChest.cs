using System.Collections.Generic;
using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    public sealed partial class RewardOpening
    {
        Transform chest, vault, capsule, hinge, capsuleLid, crown;
        readonly Transform[] lights = new Transform[3];
        Material enamel, jewel;

        // Round each corner by projecting the outer grid onto a smaller box plus a radius.
        Mesh Bevel(Vector3 size, float radius)
        {
            var points = new List<Vector3>();
            var normals = new List<Vector3>();
            var indices = new List<int>();
            Vector3 h = size * .5f;
            Vector3 core = h - Vector3.one * radius;
            for (int face = 0; face < 6; face++)
            {
                int a = face / 2, b = (a + 1) % 3, c = (a + 2) % 3;
                float Grid(int axis, int k) => (k < 3 ? -1 : 1) *
                    (h[axis] - radius * Mathf.Min(k, 5-k) * .5f);
                for (int j = 0; j < 6; j++)
                for (int i = 0; i < 6; i++)
                {
                    Vector3 p = Vector3.zero;
                    p[a] = face % 2 == 0 ? h[a] : -h[a];
                    p[b] = Grid(b,i);
                    p[c] = Grid(c,j);
                    Vector3 contact = Vector3.Min(core, Vector3.Max(-core,p));
                    Vector3 n = (p-contact).normalized;
                    int k = points.Count;
                    points.Add(contact + n * radius);
                    normals.Add(n);
                    if (i*j != 0) indices.AddRange(new[]{k-7,k-6,k,k-7,k,k-1});
                }
            }
            Mesh mesh = Own(new Mesh());
            mesh.SetVertices(points);
            mesh.SetNormals(normals);
            mesh.SetTriangles(indices,0);
            return mesh;
        }

        void BuildChest()
        {
            chest = Node("Vault",transform);
            chest.localScale = Vector3.one * .01f;
            vault = Node("Treasure chest",chest);
            hinge = Node("Lid hinge",vault);
            hinge.localPosition = new Vector3(0,14,132);
            enamel = Surface(metal,0);
            jewel = Surface(metal,0);
            Material Finish(string hex)
            {
                var m = Surface(metal,0);
                m.SetColor("_Tint",Ink(hex));
                return m;
            }
            var gold = Finish("FFB21F");
            var trim = Finish("FFF08A");
            var dark = Finish("231344");
            var steel = Finish("503273");
            void Part(Transform parent, Material mat, float x,float y,float z,
                float w,float h,float depth,float r,float twist=0)
            {
                Transform part = Node("Shell",parent);
                part.localPosition = new Vector3(x,y,z);
                part.localRotation = Quaternion.Euler(0,0,twist);
                part.gameObject.AddComponent<MeshFilter>().sharedMesh = Bevel(new Vector3(w,h,depth),r);
                part.gameObject.AddComponent<MeshRenderer>().sharedMaterial = mat;
            }
            Part(vault,dark,0,-74,0,436,178,272,29);
            Part(vault,enamel,0,-76,0,440,133,277,19);
            Part(vault,gold,0,-144,0,455,39,285,15);
            Part(vault,gold,0,0,0,455,32,286,11);
            Part(vault,jewel,0,15,0,403,9,231,4);
            Part(hinge,dark,0,64,-132,439,119,267,28);
            Part(hinge,enamel,0,82,-132,447,126,279,38);
            Part(hinge,gold,0,25,-132,457,34,288,11);
            for (int s=-1;s<=1;s+=2)
            {
                Part(vault,gold,s*158,-77,0,49,150,288,12);
                Part(hinge,gold,s*158,83,-132,49,135,291,23);
                Part(vault,steel,s*158,-80,-145,24,24,9,4,45);
                Part(hinge,trim,s*158,82,-280,19,19,8,3,45);
                Part(vault,dark,s*162,-165,0,81,28,234,11);
            }
            Part(hinge,dark,0,-24,-289,158,158,30,26,45);
            Part(hinge,gold,0,-20,-305,139,139,26,22,45);
            Part(hinge,trim,0,-16,-319,108,108,18,17,45);
            Part(hinge,steel,0,-16,-330,86,86,13,14,45);
            Part(hinge,jewel,0,-16,-341,65,65,15,10,45);

            crown = Node("Royal crest",hinge);
            crown.localPosition = new Vector3(0,142,-177);
            var ruby = Finish("EF184D");
            Part(crown,gold,0,14,0,180,40,52,10);
            Part(crown,trim,0,6,-23,183,12,11,5);
            for(int i=-1;i<=1;i++)
            {
                Part(crown,gold,66*i,i==0?49:35,0,52,52,41,9,45);
                Part(crown,ruby,66*i,i==0?49:35,-23,24,24,11,5,45);
            }

            // The upgrade capsule shares the hinge timing, with its own chassis and illuminated face.
            capsule = Node("Upgrade capsule",chest);
            capsuleLid = Node("Capsule lid",capsule);
            capsuleLid.localPosition = new Vector3(0,15,130);
            var pearl = Finish("C4DBFF");
            var navy = Finish("17214D");
            Part(capsule,navy,0,-74,0,354,193,243,56);
            Part(capsule,enamel,0,-77,0,364,151,275,44);
            Part(capsule,jewel,0,9,0,363,16,268,7);
            Part(capsuleLid,navy,0,72,-130,366,140,245,48);
            Part(capsuleLid,enamel,0,95,-130,355,134,281,44);
            Part(capsuleLid,pearl,0,145,-130,184,47,108,22);
            for(int side=-1;side<=1;side+=2)
            {
                Part(capsule,navy,side*181,-77,0,77,159,246,36);
                Part(capsule,pearl,side*187,-62,0,65,124,254,32);
                Part(capsuleLid,pearl,side*179,65,-130,67,113,253,33);
                Part(capsuleLid,jewel,side*177,3,-130,69,15,231,7);
            }
            Part(capsuleLid,pearl,0,2,-269,234,184,43,21);
            Part(capsuleLid,navy,0,2,-290,213,163,32,15);
            for(int i=0;i<2;i++)
            for(int side=-1;side<=1;side+=2)
                Part(capsuleLid,i==0?enamel:jewel,side*34,-28+i*54,-311,94,24,12,6,-side*32);
            Part(capsule,navy,0,-111,-131,166,43,25,12);
            for(int i=0;i<3;i++)
            {
                Part(capsule,steel,47*(i-1),-111,-145,36,19,6,3);
                lights[i] = Node("Charge",capsule);
                Part(lights[i],jewel,47*(i-1),-111,-149,36,19,6,3);
            }
        }
    }
}
