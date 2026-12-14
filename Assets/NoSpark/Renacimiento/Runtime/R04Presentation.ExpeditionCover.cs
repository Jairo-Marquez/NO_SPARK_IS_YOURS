using UnityEngine;

namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Presentation
    {
        void BuildExpeditionCover()
        {
            var cover=host.Session.Combat.ExpeditionCover;
            if(cover.kind==ExpeditionCoverKind.None)return;
            var box=cover.footprint;
            var center=new V((box.xMin+box.xMax)*.5f,(box.yMin+box.yMax)*.5f);
            var size=new V(box.xMax-box.xMin,box.yMax-box.yMin);
            string room=host.Session.State.Temporary.Space;
            // Conservar el volumen físico. El filete lateral ocupa dos píxeles en el contacto.
            if (room == WorldGraph.FirstDeliveryHall || room == WorldGraph.ReturnSluice)
                size = new V(size.x-.10f,size.y);
            if (PaintedDistribution)
            {
                PaintDistributionProp("bastidor", center, size * 1.10f, 7);
                return;
            }
            if (PaintedAntechamber)
            {
                PaintAntechamberProp("soporte", center, size * 1.12f, 7);
                return;
            }
            if (HasPaintedExpeditionFurniture(room))
            {
                string texture=room switch
                {
                    StableIds.Encounter => "lavadero-entrada-carro",
                    WorldGraph.Beds => "bancales-testero",
                    WorldGraph.Canal => "canal-cubierta",
                    WorldGraph.Head => "cabecera-zapatas",
                    WorldGraph.EchoTurns => "turnos-refuerzo",
                    WorldGraph.EchoDepot => "lectura-cobertura",
                    _ => null
                };
                if (texture != null)
                {
                    if (PaintedLaundryEntry) DrawLaundryContactShadow("carro", center, size);
                    PaintExpeditionSolid(texture,box,7);
                    return;
                }
            }
            const string environment="Art/Environment/";
            const string vivero="ViveroC04/";
            const string label="Cobertura ambiental · ";
            // The visible support fills the exact blocking footprint. Furniture and fittings sit within it.
            SpriteRenderer Layer(string name,string texture,float y,float width,float depth,bool vertical=false)
            {
                V fit=vertical?new V(size.y*depth,size.x*width):new V(size.x*width,size.y*depth);
                var part=Image(label+name,"NoSpark/Renacimiento/"+texture,center+new V(0,y*size.y),fit,7);
                if(vertical)part.transform.localRotation=Quaternion.Euler(0,0,90);
                return part;
            }
            Color support=cover.kind switch
            {
                ExpeditionCoverKind.Crates or ExpeditionCoverKind.Table or ExpeditionCoverKind.Files or ExpeditionCoverKind.Quay
                    =>new Color(.42f,.30f,.22f),
                ExpeditionCoverKind.Ceramics or ExpeditionCoverKind.Planter=>new Color(.41f,.32f,.27f),
                _=>new Color(.29f,.35f,.36f)
            };
            var plinth=Image(label+"base",null,center,size,6);
            plinth.color=support;
            switch(cover.kind)
            {
                case ExpeditionCoverKind.Crates:
                    Layer("dos cajas de carga",environment+"crate",.25f,1,.5f);
                    Layer("caja baja",environment+"crate",-.25f,.88f,.5f).color=new Color(.87f,.94f,1);
                    break;
                case ExpeditionCoverKind.Duct:
                    Layer("conducto encamisado","TramaC03/conducto",0,1,1,true);
                    break;
                case ExpeditionCoverKind.Ceramics:
                    Layer("bandeja de cerámica",environment+"ceramics_repaired",.24f,1,.52f);
                    Layer("bandeja inferior",environment+"ceramics_repaired",-.25f,1,.47f);
                    break;
                case ExpeditionCoverKind.Brace:
                    Layer("refuerzo remachado",environment+"wall",0,1,1,true);
                    Layer("placa estriada",environment+"grate",0,.68f,.34f);
                    break;
                case ExpeditionCoverKind.Grille:
                    Layer("bastidor de reja",environment+"grate",0,1,1);
                    Layer("travesaño",environment+"pipe",.05f,1,.14f);
                    break;
                case ExpeditionCoverKind.Planter:
                    Layer("bancal de siembra",vivero+"bancal",0,1,1,true);
                    break;
                case ExpeditionCoverKind.Pillars:
                    Layer("columna anclada",vivero+"anclaje",.25f,1,.47f);
                    Layer("anclaje bajo",vivero+"anclaje",-.25f,.83f,.43f);
                    break;
                case ExpeditionCoverKind.Table:
                    Layer("mesa de trabajo",environment+"workbench",0,1,1,true);
                    Layer("sobres",vivero+"sobres",.26f,.54f,.23f);
                    break;
                case ExpeditionCoverKind.Files:
                    Layer("estante de fichas",environment+"wall",0,1,1,true);
                    Layer("archivo superior",vivero+"sobres",.28f,.76f,.32f);
                    Layer("archivo inferior",vivero+"sobres",-.28f,.76f,.32f);
                    break;
                case ExpeditionCoverKind.Quay:
                    Layer("tablero de atraque",environment+"wall",0,1,1,true);
                    Layer("amarre",vivero+"anclaje",.22f,.83f,.31f);
                    break;
            }
        }
    }
}
