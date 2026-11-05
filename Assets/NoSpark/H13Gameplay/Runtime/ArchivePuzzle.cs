using NoSpark.Operation;

namespace NoSpark.H13Gameplay
{
    public readonly struct ArchiveAction
    {
        public readonly int Mask;
        public readonly string Message;
        public readonly bool ShiftCover, Accepted;
        public ArchiveAction(int mask,string message,bool accepted=false,bool shiftCover=false)
        { Mask=mask;Message=message;Accepted=accepted;ShiftCover=shiftCover; }
    }

    public static class ArchivePuzzle
    {
        public static ArchiveAction Act(ArchiveRoom room,int mask,int control,bool shifted)
        {
            var spec=ArchiveRoomSpec.Get(room);
            if(control<0 || control>=spec.Controls.Length)return new ArchiveAction(mask,"Acércate al control.");
            if(room==ArchiveRoom.Guardian)return new ArchiveAction(mask,"Solicitud de desplazamiento.",true,true);
            int bit=1<<control;
            if(control==0 && (room==ArchiveRoom.Stacks || room==ArchiveRoom.Counterweights) && (mask&1)!=0 && !shifted)
                return new ArchiveAction(mask,"Reintento solicitado. Despeja el carril.",true,true);
            if((mask&bit)!=0)
                return new ArchiveAction(mask,control==0?Reference(room)??"Ya consta en el índice.":"Ya consta en el índice.");
            switch(room)
            {
                case ArchiveRoom.Gallery:
                    return Ordered(mask,control,control==0?"Ficha: las etiquetas ligan cada servicio a un índice.":"Primer fragmento registrado.");
                case ArchiveRoom.Labels:
                    return Pattern(mask,control,3,"Tira de lectura: I → III → II.");
                case ArchiveRoom.Stacks:
                case ArchiveRoom.Counterweights:
                    if(control==0)return new ArchiveAction(mask|bit,"Aviso de un segundo. Deja libre el carril.",true,true);
                    if(control==1 && !shifted)return new ArchiveAction(mask,"Espera a que el anaquel alcance el otro anclaje.");
                    return Ordered(mask,control,"Anclaje comprobado.");
                case ArchiveRoom.Crossing:
                    if(control==2)return (mask&3)!=0?new ArchiveAction(mask|4,"Ala anotada. El taller queda al otro lado.",true):
                        new ArchiveAction(mask,"Elige una de las dos alas.");
                    if((mask&3)!=0)return new ArchiveAction(mask,"El desvío de esta salida ya está fijado.");
                    return new ArchiveAction(mask|bit,control==0?"Lectura abierta. Busca el índice del este.":
                        "Custodia abierta. Cruza al ritmo del aviso ámbar.",true);
                case ArchiveRoom.Loom:
                    return Pattern(mask,control,2,"Guía: primero la hebra de origen y después la de validación.");
                case ArchiveRoom.Collation:
                    if(control==0)return new ArchiveAction(1,"Busca las dos tiras con doble muesca.",true);
                    if((mask&1)==0)return new ArchiveAction(mask,"Examina la marca de origen.");
                    if(control==2)return new ArchiveAction(1,"La marca es distinta. Vuelve a cotejar el par.");
                    if(control==4 && (mask&11)!=11)return new ArchiveAction(mask,"Falta una de las dos tiras compatibles.");
                    return new ArchiveAction(mask|bit,control==4?"Segundo fragmento verificado.":"Tira compatible.",true);
                case ArchiveRoom.Vault:
                    return Ordered(mask,control,control==2?"Segundo fragmento verificado.":"Sello asegurado.");
                case ArchiveRoom.Echoes:
                    return Ordered(mask,control,control==2?"Índice recuperado. Orden Quietud: sectores aislados.":
                        control==1?"El eco repite una instrucción de aislamiento.":"Emisión localizada.");
                default:return new ArchiveAction(mask,"Control no disponible.");
            }
        }

        static string Reference(ArchiveRoom room)
        {
            switch(room)
            {
                case ArchiveRoom.Labels:return "Tira de lectura: I → III → II.";
                case ArchiveRoom.Loom:return "Guía: origen antes de validación.";
                case ArchiveRoom.Collation:return "Busca las dos tiras con doble muesca.";
                case ArchiveRoom.Gallery:return "Ficha: las etiquetas ligan cada servicio a un índice.";
                default:return null;
            }
        }

        static ArchiveAction Ordered(int mask,int control,string success)
        {
            int prior=(1<<control)-1;
            return (mask&prior)==prior?new ArchiveAction(mask|(1<<control),success,true):
                new ArchiveAction(mask,"Falta comprobar el paso anterior.");
        }

        static ArchiveAction Pattern(int mask,int control,int middle,string clue)
        {
            if(control==0)return new ArchiveAction(1,clue,true);
            if((mask&1)==0)return new ArchiveAction(mask,"Lee primero la tira de referencia.");
            int last=middle+1;
            int solved=(1<<last)-1;
            if(control==last)
                return (mask&solved)==solved?new ArchiveAction(mask|(1<<control),"Secuencia verificada.",true):
                    new ArchiveAction(mask,"La secuencia aún no está completa.");
            int expected=mask==1?1:mask==3?middle:2;
            if(middle==2)expected=mask==1?2:1;
            return control==expected?new ArchiveAction(mask|(1<<control),"Marca encajada.",true):
                new ArchiveAction(1,"El patrón se reinició. Consulta la tira junto al lector.");
        }

        public static bool DoorOpen(ArchiveRoom room,int index,int mask)
        {
            switch(room)
            {
                case ArchiveRoom.Gallery:case ArchiveRoom.Vault:return (mask&1)!=0;
                case ArchiveRoom.Labels:return (mask&15)==15;
                case ArchiveRoom.Crossing:return (mask&(1<<index))!=0;
                case ArchiveRoom.Loom:return (mask&7)==7;
                case ArchiveRoom.Counterweights:return index==0?(mask&1)!=0:(mask&3)==3;
                case ArchiveRoom.Echoes:return (mask&3)==3;
                default:return false;
            }
        }
    }
}
