using System.Collections.Generic;
using UnityEngine;
namespace NoSpark.StageA
{
    public readonly struct HelpEntry
    {
        public readonly string Key,Name,Short,Detail;
        public HelpEntry(string key,string name,string brief,string detail){Key=key;Name=name;Short=brief;Detail=detail;}
    }
    public static class PlayerLanguage
    {
        public static bool ShowDetails;
        public static readonly HelpEntry[] Entries={
            new HelpEntry("spark","Chispa","Marca a un enemigo; otro golpe puede descargar energía sobre un vecino.","La marca dura 3 s. Otro impacto directo propio descarga 8 de daño a un enemigo a 70 px. Sin vecino válido, la marca no se consume."),
            new HelpEntry("frost","Escarcha","Ralentiza al enemigo durante 2 s.","Reduce el movimiento un 25 %. Prevalece la mayor ralentización. Cedida: ventilación cada 6 s, aviso 0,8 s y área de 45 px durante 2 s; también te ralentiza."),
            new HelpEntry("ember","Brasa","Quema al enemigo durante 3 s.","3 daño/s durante 3 s; refresca duración, no intensidad. Cedida: un impacto activa la rejilla; aviso 0,8 s, peligro 2 s, pulsos de 6 cada 0,5 s y recuperación 3 s. También puede dañarte."),
            new HelpEntry("keep","Conservar el efecto","Tu habilidad mantiene el poder; las máquinas no lo reciben.","No se sella ningún canal. Puedes comparar trazados antes de confirmar. Tu elección dura el distrito; el taller permite una revisión confirmada."),
            new HelpEntry("donate","Entregar el efecto a las máquinas — cesión","Tu canal pierde ese efecto temporalmente; el escenario lo utiliza.","GANAS: aparatos activos. PIERDES: la propiedad personal del canal sellado. RIESGO: también pueden afectarte. DURACIÓN: hasta terminar el distrito o revisar en taller; la casilla se reserva y el efecto regresa."),
            new HelpEntry("cross","Cruce — máquinas por el centro","Consulta las líneas: pueden dominar la zona central y cortarte el paso.","La vista usa las posiciones reales del escenario seleccionado. Las líneas de Chispa dañan a ambos bandos. Una previsualización no confirma ni gasta revisión."),
            new HelpEntry("edge","Borde — máquinas por los lados","Consulta los laterales y atrae enemigos hacia las máquinas.","La geometría real determina las zonas afectadas; no hay inmunidad para el protagonista. Cambiar el dibujo de consulta no modifica el trazado confirmado."),
            new HelpEntry("frame","Bastidor — tus dos habilidades","Cada canal combina cuándo, cómo y con qué propiedad atacar.","Activador: cuándo ocurre (Manual, Paso, Aguja o Ritmo). Forma: trayectoria o área. Efecto: propiedad. Los canales A y B tienen carga y recarga independientes."),
            new HelpEntry("revision","Revisión — cambiar de decisión en el taller","Puedes revisar la cesión una vez por distrito.","Solo confirmar un cambio consume la revisión. Cancelar conserva lo anterior. Al terminar el distrito recuperas el efecto y comienza una nueva decisión en el siguiente."),
            new HelpEntry("money","Remaches — dinero del intento","Compra en el taller o recicla piezas que no quieras.","Principal: 10; guardián: 30. Rechazar oferta: 8; reciclar pieza: 6; reliquia: 10. El saldo no es permanente. Taller: pieza 30, reliquia 55, cura 25, renovar 15."),
            new HelpEntry("reserve","Reserva — seis piezas guardadas","Equipar intercambia la pieza; no crea una copia.","Si está llena elige explícitamente cuál reemplazar. La pieza anterior se recicla por 6. El efecto cedido permanece en su casilla protegida."),
            new HelpEntry("rescue","Rescate — abrir y escapar","Abre tres cierres y llega a la salida; matar es opcional.","Pulsa E junto a I, II y III. Después confirma extracción en la salida. La recompensa es la del encuentro, no por cada enemigo."),
            new HelpEntry("disconnect","Desconexión — apagar y extraer","Apaga cobertura, instalación local y núcleo; después sal.","Tres interruptores distintos. Comprueba las consecuencias visibles y confirma extracción con E. No hace falta eliminar todas las amenazas."),
            new HelpEntry("shop","Taller — comprar y revisar","Después del cuarto encuentro puedes ajustar tu equipo.","Cuatro piezas y una reliquia, cura limitada y renovación de inventario. Renovar no repone la cura. Las devoluciones de Cámara aún tienen las limitaciones heredadas documentadas."),
            new HelpEntry("save","Guardar — conservar el punto seguro","Puedes volver al refugio y reanudar la misma expedición.","Este candidato conserva los puntos de control del formato 2. Durante combate no hay suspensión exacta: salir conserva el último punto seguro. No se promete reiniciar un aviso como si fuera una carga exacta."),
            new HelpEntry("shell","Carcasa — elegir una variante","Cambia ventajas y límites, no añade niveles permanentes.","Remendadora inicial; Corredora tras rescate; Custodia tras restaurar Fundición. Acumuladora sigue bloqueada hasta Embalse."),
            new HelpEntry("relic","Reliquia — una regla adicional","Tienes tres ranuras; compara su beneficio y su coste.","Batería y Dínamo se excluyen. Aislante reduce daño cedido, no peligros locales. Costura cura al resolver guardián; Fusible se consume una vez por intento. Cámara permite devolución con límites pendientes."),
            new HelpEntry("route","Ruta — elegir el próximo encuentro","Elegir cierra la alternativa; las ramas vuelven a reunirse.","Consulta objetivo, enemigos, aparatos y categoría de recompensa en las dos posiciones siguientes. No eliges dos recompensas ni añades encuentros al contador.")
        };
        public static HelpEntry Get(string key){foreach(var e in Entries)if(e.Key==key)return e;throw new KeyNotFoundException(key);}
        public static string Effect(EffectKind e)=>e==EffectKind.Chispa?Get("spark").Short:e==EffectKind.Escarcha?Get("frost").Short:e==EffectKind.Brasa?Get("ember").Short:e==EffectKind.Eco?"Eco personal · repite 30 % del daño tras 0,6 s.":"Sin propiedad personal adicional.";
        public static void Glossary(ref bool details){details=GUILayout.Toggle(details,"Mostrar números y límites");ShowDetails=details;foreach(var e in Entries){ReadableUI.Title(e.Name);GUILayout.Label(details?e.Detail:e.Short);}}
    }
    public static class DecisionMap
    {
        public static void Draw(StageASession s,LayoutKind layout,float width)
        {
            var room=s.Scenario(s.PreviewRoomIndex);var nodes=room.Conductors(layout);
            GUILayout.Label(PlayerLanguage.Get(layout==LayoutKind.Cruce?"cross":"edge").Name);
            Rect box=GUILayoutUtility.GetRect(width,150);ReadableUI.Backdrop(box);Color saved=GUI.color;
            System.Func<Vector2,Vector2> project=p=>new Vector2(box.x+(p.x+10)/20*box.width,box.y+(3.8f-p.y)/7.6f*box.height);
            GUI.color=Color.gray;foreach(var r in room.Cover){var p=project(new Vector2(r.xMin,r.yMax));GUI.DrawTexture(new Rect(p.x,p.y,r.width/20*box.width,r.height/7.6f*box.height),Texture2D.whiteTexture);}
            for(int i=0;i<4;i+=2){var a=project(nodes[i]);var b=project(nodes[i+1]);var matrix=GUI.matrix;GUI.color=StageVisuals.Cyan;GUIUtility.RotateAroundPivot(Mathf.Atan2(b.y-a.y,b.x-a.x)*Mathf.Rad2Deg,a);for(float x=0;x<Vector2.Distance(a,b);x+=12)GUI.DrawTexture(new Rect(a.x+x,a.y,7,3),Texture2D.whiteTexture);GUI.matrix=matrix;}
            GUI.color=saved;GUILayout.Label("Líneas discontinuas: trayectoria de Chispa. Para Brasa/Escarcha, los aparatos son centros de área, no arcos.");
        }
    }
}
