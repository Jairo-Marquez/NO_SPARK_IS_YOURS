using System;
using System.IO;
using UnityEngine;
using UnityEditor;
namespace NoSpark.Renacimiento.Editor
{
    // Native-pixel provisional drawing. No resampling of rejected or unapproved concept art.
    public static class R04ArtAuthoring
    {
        static readonly Color32 Outline=new Color32(23,25,31,255),Coal=new Color32(48,49,60,255),Light=new Color32(70,71,82,255),Copper=new Color32(182,111,68,255),Amber=new Color32(246,177,61,255),Cyan=new Color32(72,222,213,255);
        public const string PathName="Assets/NoSpark/Renacimiento/Resources/NoSpark/Renacimiento/miga-review.png";
        public static void Create()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop Play");if(File.Exists(PathName))throw new InvalidOperationException("Do not replace previous art");
            Directory.CreateDirectory(Path.GetDirectoryName(PathName));var texture=new Texture2D(640,256,TextureFormat.RGBA32,false);var pixels=new Color32[640*256];
            for(int dir=0;dir<4;dir++)for(int frame=0;frame<10;frame++){
                int ox=frame*64,oy=dir*64;int bob=frame>=1&&frame<=4?(frame%2):0,step=frame>=1&&frame<=4?(frame==1||frame==2?2:-2):0;
                Action<int,int,Color32> dot=(x,y,c)=>{if(x>=0&&x<64&&y>=0&&y<64)pixels[(oy+y)*640+ox+x]=c;};
                Action<int,int,int,int,Color32> ellipse=(cx,cy,rx,ry,c)=>{for(int y=-ry;y<=ry;y++)for(int x=-rx;x<=rx;x++)if(x*x/(float)(rx*rx)+y*y/(float)(ry*ry)<=1)dot(cx+x,cy+y,c);};
                Action<int,int,int,int,Color32> box=(x,y,w,h,c)=>{for(int py=y;py<y+h;py++)for(int px=x;px<x+w;px++)dot(px,py,c);};
                // Natural tail behind the body, short feet and compact body; no adult human proportions.
                int tail=dir==2?-1:1;for(int i=0;i<19;i++){int x=32+tail*(8+i),y=16+(int)(5*Mathf.Sin(i*.13f+frame*.25f));ellipse(x,y,3,3,Outline);ellipse(x,y+1,2,2,Coal);}
                ellipse(26,12+step,5,3,Outline);ellipse(38,12-step,5,3,Outline);ellipse(26,13+step,4,2,Light);ellipse(38,13-step,4,2,Light);
                ellipse(32,25+bob,10,13,Outline);ellipse(32,26+bob,9,12,Coal);ellipse(31,29+bob,7,9,Light);
                ellipse(21,26-step/2,4,7,Outline);ellipse(43,26+step/2,4,7,Outline);ellipse(21,27-step/2,3,6,Coal);ellipse(43,27+step/2,3,6,Coal);
                int face=dir==1?3:dir==2?-3:0;ellipse(32+face,43+bob,15,12,Outline);ellipse(32+face,44+bob,14,11,Coal);ellipse(31+face,46+bob,12,8,Light);
                for(int i=0;i<11;i++){int half=5-i/2;for(int x=-half;x<=half;x++){dot(22+face+x,50+bob+i,Outline);dot(42+face+x,50+bob+i,Outline);if(i<8&&Math.Abs(x)<half){dot(22+face+x,50+bob+i,Coal);dot(42+face+x,50+bob+i,Coal);}}}
                if(dir!=3){
                    int[] eyes=dir==1?new[]{40}:dir==2?new[]{24}:new[]{26,38};foreach(int x in eyes){ellipse(x,44+bob,4,5,Outline);ellipse(x,44+bob,3,4,Amber);box(x,43+bob,2,5,Outline);dot(x-1,46+bob,new Color32(255,235,187,255));}
                    box(31+face,37+bob,3,2,Outline);dot(32+face,35+bob,Outline);
                    box(24,26+bob,3,9,Copper);box(37,26+bob,3,9,Copper);
                }else{
                    // Empty dorsal cavity is filled by the live heart renderer only while in the frame.
                    ellipse(32,28+bob,8,9,Outline);ellipse(32,29+bob,7,8,Copper);ellipse(32,29+bob,5,6,Outline);box(23,21+bob,3,13,Copper);box(39,21+bob,3,13,Copper);
                }
                if(frame==5){for(int y=19;y<49;y+=7)box(dir==2?46:11,y,5,1,Cyan);}
                if(frame==6||frame==7){box(dir==2?12:45,25,7,3,Copper);}
                if(frame==8){box(25,42,4,1,Amber);box(37,42,4,1,Amber);}
                if(frame==9){for(int y=10;y<64;y++)for(int x=0;x<64;x++){var c=pixels[(oy+y)*640+ox+x];if(c.a>0){dot(x,y,new Color32(c.r,c.g,c.b,130));}}}
            }
            texture.SetPixels32(pixels);texture.Apply();File.WriteAllBytes(PathName,texture.EncodeToPNG());UnityEngine.Object.DestroyImmediate(texture);AssetDatabase.ImportAsset(PathName);
            var importer=(TextureImporter)AssetImporter.GetAtPath(PathName);importer.textureType=TextureImporterType.Default;importer.filterMode=FilterMode.Point;importer.mipmapEnabled=false;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.alphaIsTransparency=true;importer.SaveAndReimport();
        }
    }
}
