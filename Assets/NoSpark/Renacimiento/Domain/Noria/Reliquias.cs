using System;
using System.Collections.Generic;
namespace NoSpark.Renacimiento
{
    public sealed class Relic
    {
        public readonly string Name,Text;
        public readonly int Rarity,Max;
        public Relic(string name,int rarity,int max,string text){Name=name;Rarity=rarity;Max=max;Text=text;}
        public static readonly string[] Ranks={"Común","Rara","Épica","Legendaria"};
        public static readonly Relic[] All={
            new("Punta de plata",0,6,"+4 de daño base por aguja."),
            new("Reloj alado",1,5,"Reduce 0,07 s la espera entre lanzamientos."),
            new("Rubí afilado",0,5,"+9 puntos de probabilidad de crítico. Un crítico duplica el daño."),
            new("Catalejo",0,4,"+3 de alcance y +2 de daño base por aguja."),
            new("Punta de jade",0,5,"+20 % de velocidad de aguja y +2 de daño base."),
            new("Aguja gemela",2,3,"Lanza 2 agujas laterales más por disparo. Cada una hace el 65 % de daño."),
            new("Espina de hierro",1,3,"Tus agujas atraviesan a un enemigo adicional."),
            new("Carrete roto",2,1,"Tus agujas se dividen en dos fragmentos de 8 de daño que heredan tus efectos."),
            new("Rebote dorado",0,4,"+25 % de daño por cada rebote contra una pared."),
            new("Alas de seda",0,5,"Reduce 0,12 s la espera entre esquivas."),
            new("Corazón de caldera",2,4,"Los impactos de aguja infligen 9 de daño a los enemigos cercanos al blanco."),
            new("Bobina eléctrica",1,4,"Al impactar, un rayo de 12 de daño salta a otro enemigo cercano."),
            new("Reloj fracturado",1,3,"Los enemigos a menos de 5 metros se mueven un 15 % más despacio."),
            new("Veneno de cobre",0,5,"Las agujas envenenan durante 3 s. Inflige 5 de daño por segundo."),
            new("Órbita violeta",2,4,"Cada 3 s, emite una onda de 18 de daño a 4 metros a tu alrededor."),
            new("Hilo carmesí",1,3,"Recupera 1 de vida por cada baja."),
            new("Escudo del Nudo",0,4,"Reduce un 10 % el daño recibido."),
            new("Campana guardiana",2,2,"Bloquea un golpe adicional al comienzo de cada oleada."),
            new("Botas del correo",0,5,"+8 % de velocidad al caminar."),
            new("Nueve vidas",3,1,"Una vez por intento, revive con la vida llena y 2 s de protección."),
            new("Pacto de ceniza",3,1,"Duplica el daño de tus agujas, pero pierdes 50 de vida máxima."),
            new("Sol del patio",1,4,"+20 % de daño de aguja con al menos el 80 % de vida."),
            new("Luna de hollín",1,4,"+40 % de daño de aguja con la mitad de la vida o menos."),
            new("Rosa de espinas",0,4,"Al perder vida, inflige 30 de daño a los enemigos en 6 metros."),
            new("Cristal de escarcha",1,3,"Los impactos frenan al blanco un 20 % durante 2 s."),
            new("Imán del taller",2,3,"Las agujas giran hasta 65° por segundo hacia objetivos visibles."),
            new("Barril de pólvora",1,4,"Al caer, cada enemigo explota e inflige 20 de daño en 3 metros."),
            new("Noria de bolsillo",1,4,"Al esquivar emites una onda de 18 de daño en 3 metros."),
            new("Pluma de cuervo",0,4,"La esquiva recorre 0,35 metros más."),
            new("Fuegos fatuos",3,1,"Dos espíritus atacan cada 1,2 s. Cada uno inflige 21 de daño a un enemigo visible."),
            new("Corona quebrada",1,4,"+35 % de daño de aguja contra guardianes."),
            new("Trébol de latón",1,3,"Mejora la probabilidad de hallar reliquias raras o mejores y da +4 puntos de crítico."),
            new("Brújula de caza",0,4,"+25 % de daño de aguja si el blanco está a más de 5 metros de ti."),
            new("Cuerno de la fragua",0,4,"+35 % de daño de aguja contra enemigos con toda la vida."),
            new("Espejo de ámbar",2,3,"Al esquivar destruyes los proyectiles hostiles en 3 metros. Cada uno dispara un rayo de 16 de daño."),
            new("Agua del canal",0,4,"Cura 16 de vida ahora y recupera 3 más tras cada oleada."),
            new("Pluma de fénix",1,4,"Las agujas queman al blanco durante 2 s. Inflige 8 de daño por segundo."),
            new("Engranaje maestro",1,4,"Cada tercer disparo causa un 50 % más de daño de aguja."),
            new("Estrella errante",3,1,"Cada 4 s, cae una estrella de 65 de daño sobre el enemigo visible más fuerte y su entorno."),
            new("Amatista",1,4,"+50 % al multiplicador de daño crítico y +3 puntos de probabilidad de crítico."),
            new("Abanico de seda",2,1,"Cada segundo disparo añade dos agujas abiertas al 70 % de daño."),
            new("Bumerán violeta",1,1,"Cada lanzamiento añade una aguja hacia atrás al 85 % de daño."),
            new("Alas del canal",2,1,"Lanza una aguja a cada lado al 60 % de daño."),
            new("Espiral celeste",3,1,"Cada cuatro disparos suelta una corona de 12 agujas."),
            new("Ojo del vigía",1,2,"Cada tercer disparo alcanza con un rayo de 32 al rival más lejano."),
            new("Goma saltarina",0,2,"Las agujas ganan un rebote y 2 metros de alcance."),
            new("Disco dentado",1,2,"+45 % de daño por enemigo ya atravesado por la misma aguja."),
            new("Guante de seda",0,3,"+12 % de daño de aguja mientras caminas."),
            new("Dado del tahúr",1,1,"Una de cada seis agujas, al azar, golpea con el triple de fuerza."),
            new("Prisma del alba",3,1,"Cada aguja quema, envenena y enfría a su objetivo."),
            new("Furia de latón",0,3,"+22 % de daño de aguja a menos de 3 metros."),
            new("Águila solar",1,2,"+25 % de daño de aguja cuando queda un solo rival."),
            new("Calavera de cuarzo",2,1,"Las agujas rematan a rivales comunes con un 25 % de vida o menos."),
            new("Máscara del baile",0,3,"+24 % de daño de aguja durante 1,5 s tras esquivar."),
            new("Rosa de cuatro puntas",2,1,"Cada cuarta baja lanza 8 agujas en círculo desde Miga."),
            new("Astrolabio",0,3,"+4 de daño base por cada 10 oleadas superadas, hasta +12. Ganas +1 al tomarlo."),
            new("Metrónomo",1,1,"El primer disparo y cada sexto disparo son críticos seguros."),
            new("Loto azul",0,3,"+18 % de daño de aguja tras estar quieta 0,4 s."),
            new("Caja de música",2,2,"Cada 5 disparos, una onda de sonido inflige 32 de daño en 6 metros."),
            new("Peonza de rubí",1,2,"Al esquivar, salen 6 agujas al 45 % de daño."),
            new("Carbón vivo",0,3,"Cada aguja quema durante 2 s e inflige 5 de daño por segundo."),
            new("Cáliz de lava",1,2,"Al derrotar a un rival, quema a sus vecinos en 3 metros e inflige 16 de daño."),
            new("Farol del sereno",1,2,"Cada 2 s quema a los rivales en 4 metros y les causa 12 de daño."),
            new("Obsidiana",0,3,"+16 % de daño de aguja contra objetivos en llamas. +1 de daño base."),
            new("Draco de la fragua",3,1,"Cada 3 s lanza una llamarada de 80 de daño sobre el rival más fuerte y sus vecinos."),
            new("Aguja de hielo",0,3,"El impacto frena un 12 % al objetivo durante 2 s."),
            new("Invierno de cristal",2,1,"Cada 5 s enfría a todos los rivales visibles y los frena un 40 % durante 2 s."),
            new("Rana del estanque",1,2,"Al esquivar, enfría e inflige 22 de daño en 4 metros."),
            new("Caracola de invierno",0,3,"+18 % de daño de aguja contra enemigos fríos. +1 de daño base."),
            new("Huevo glacial",3,1,"Cada tercer impacto en un mismo enemigo libera una onda de hielo de 50 de daño."),
            new("Colmillo verde",0,3,"Tus agujas envenenan durante 3 s e infligen 4 de daño por segundo."),
            new("Caldero de cobre",1,2,"Cada 3 s envenena al rival más cercano y a sus vecinos. Daño inicial de 25."),
            new("Seta de la ribera",1,2,"Al perder vida, propaga veneno en 6 metros e inflige 36 de daño."),
            new("Víbora de jade",0,3,"+20 % de daño de aguja contra rivales envenenados. +1 de daño base."),
            new("Escarabajo real",2,1,"Cada baja de un rival envenenado cura 3 de vida. Las agujas aplican veneno."),
            new("Chispa fugaz",0,3,"Cada cuarto disparo lanza un rayo de 24 al enemigo visible más cercano."),
            new("Nube de tormenta",2,2,"Cada 2,5 s cae un rayo de 25 sobre cada enemigo visible."),
            new("Diapasón",1,2,"Los rayos causan +30 % de daño. Cada baja lanza un rayo de 9."),
            new("Esfera de plasma",2,1,"Al bloquear o perder vida, lanza un rayo de 45 a cada enemigo visible."),
            new("Dragón del cielo",3,1,"Cada sexto impacto de aguja invoca un rayo de 100 sobre todos los rivales visibles."),
            new("Pañuelo de viento",0,2,"Tras esquivar, caminas un 25 % más rápido durante 1,5 s."),
            new("Resorte del telar",1,2,"Cada baja reduce 0,25 s la espera para esquivar."),
            new("Huella espectral",2,1,"Cada tercera esquiva otorga una barrera. Máximo de 4 por este efecto."),
            new("Sandalias del alba",1,2,"Al esquivar, quedas protegida durante 0,26 s desde el inicio."),
            new("Capa desgarrada",2,1,"Tras perder vida, tus agujas duplican su daño durante 3 s."),
            new("Corazón de vidrio",0,3,"+10 de vida máxima. Recupera 10 al elegirlo."),
            new("Miel del huerto",0,3,"Recupera 2 de vida cada 4 s de combate."),
            new("Caparazón de río",0,3,"Recibes un 15 % menos de daño con la mitad de vida o menos."),
            new("Yelmo del guardián",1,2,"Al empezar una oleada con guardián, obtén dos barreras."),
            new("Ciudad de cristal",3,1,"Empieza cada oleada con dos barreras y gana otra cada 8 s de combate."),
            new("Alfiletero",0,3,"Cada 5 bajas recuperas 4 de vida."),
            new("Cinturón de cuero",0,3,"Tras sufrir daño, la protección dura 0,2 s más."),
            new("Fuente del patio",1,2,"Una vez por oleada, al bajar del 40 % de vida recuperas 12."),
            new("Lágrima de granate",1,2,"Los críticos tienen un 20 % de probabilidad de curar 2 de vida."),
            new("Nido de brasas",3,1,"Una vez por intento, evita la derrota. Vuelves al 60 % de vida con tres barreras."),
            new("Medalla impecable",0,2,"+15 % de daño de aguja hasta perder vida en la oleada."),
            new("Balanza umbría",2,1,"Pierdes 20 de vida máxima. A cambio, cada baja cura 3 de vida y tus agujas ganan +9 de daño base."),
            new("Arena del tiempo",1,2,"Los disparos enemigos viajan un 12 % más despacio."),
            new("Perlas del remanso",0,2,"Si terminas una oleada sin perder vida, recuperas 8 adicionales."),
            new("Armadura solar",3,1,"Cada golpe que recibes se limita a 5 de daño. Cada bloqueo emite una onda de 55."),
            new("Gorrión de cobre",0,3,"Un gorrión causa 13 de daño cada 1,5 s al rival visible más cercano."),
            new("Luciérnaga",0,3,"Cada 2 s ilumina al rival más débil con un rayo de 16."),
            new("Molino de juguete",1,2,"Cada 3 s lanza 4 agujas giratorias al 65 % de daño."),
            new("Gato de sombra",2,2,"Cada 2 s tu sombra golpea al rival más fuerte por 38 de daño."),
            new("Grifo dorado",3,1,"Cada 2,5 s el grifo ataca al rival más fuerte. Inflige 110 de daño y pulveriza disparos cercanos."),
            new("Medallón del eclipse",2,1,"Alterna cada 4 s entre +50 % de daño de aguja y un 50 % menos de daño recibido."),
            new("Cometa de papel",0,3,"Cada 2 s, si te mueves, inflige 21 de daño al rival más lejano."),
            new("Polilla lunar",1,2,"Cada 3 s borra los disparos a 3 metros y causa 20 de daño en ese radio."),
            new("Cola de cometa",2,2,"Cada 3 s golpea al enemigo más lejano con una explosión de 45 de daño."),
            new("Pozo de estrellas",3,1,"Cada 4 s reúne a los enemigos cercanos al más fuerte e inflige 75 de daño en el centro."),
            new("Cofre del puerto",0,2,"Obtén dos renovaciones de cartas y +2 de daño base."),
            new("Mapa del correo",1,1,"Cada tercera recompensa intenta ofrecer una sinergia nueva. +1 renovación."),
            new("Llave antigua",1,1,"Obtén una renovación ahora y otra tras cada guardián. +5 de daño base contra guardianes."),
            new("Oráculo de amatista",2,1,"Aumenta el peso de las cartas épicas y legendarias. +6 puntos de crítico."),
            new("Lámpara de deseos",3,1,"Las próximas tres recompensas incluyen una legendaria. +2 renovaciones."),
            new("Arpa de los ecos",0,3,"Cada tercera baja causa 26 de daño en 4 metros en torno al rival derrotado."),
            new("Campana del alba",1,2,"Al comenzar el combate, inflige 18 de daño a cada enemigo visible."),
            new("Péndulo de latón",0,3,"Mientras disparas, cada cuarto lanzamiento reduce en 0,4 s la espera para esquivar."),
            new("Fiesta de la chispa",2,1,"Cada 6 bajas emite dos anillos de 8 agujas al 80 % de daño."),
            new("Reloj del firmamento",3,1,"Tus reliquias periódicas se recargan un 50 % más rápido.")
        };
        public static string Affinity(int id){
            switch(id){
                case 5:case 6:case 7:case 8:case 25:case 45:case 46:return "Las agujas extra heredan los efectos de impacto.";
                case 10:case 26:case 27:case 14:case 38:case 58:case 115:return "Las ondas transmiten tus efectos elementales.";
                case 13:case 36:case 60:case 70:case 74:case 49:return "Fuego + veneno provocan una combustión.";
                case 24:case 65:case 66:case 67:case 69:return "Los rayos hacen más daño contra rivales fríos.";
                case 11:case 34:case 44:case 75:case 76:case 77:case 78:case 79:return "Los rayos transmiten elementos y rompen la escarcha.";
                case 29:case 100:case 101:case 103:case 104:case 106:return "Los aliados heredan elementos y críticos.";
                case 9:case 28:case 53:case 80:case 81:case 82:case 83:return "Potencia las ondas y los efectos de esquiva.";
                default:return "Compatible con varias reliquias.";
            }
        }
        public sealed class Reaction
        {
            public readonly int Source;
            public readonly int[] Triggers;
            public readonly string Name,Text;
            public Reaction(int source,string name,string text,params int[] triggers){
                Source=source;Name=name;Text=text;Triggers=triggers;
            }
        }
        // A reaction accepts any of its catalysts. An item can drive several reactions at once.
        public static readonly Reaction[] Links={
            new(5,"Constelación","Dos agujas laterales adicionales",7,40,41,42,43,54,59,102,118),
            new(10,"Alto horno","Explosiones incendiarias de mayor alcance",36,60,61,62,64,49),
            new(11,"Tormenta polar","El rayo salta a un segundo enemigo",24,65,66,67,68,69,12,49),
            new(26,"Nube tóxica","Al morir, propagan el veneno a 4 metros",13,70,71,72,73,74,49),
            new(27,"Marea doble","La onda de esquiva duplica su daño",9,18,28,53,59,67,80,81,82,83),
            new(2,"Prisma rojo","Cada crítico cura 1 de vida",39,48,31,56,93,113),
            new(14,"Eclipse","La órbita alcanza 6 metros",12,24,65,66,67,69,97,109,57),
            new(17,"Bastión","Una barrera extra por oleada",16,23,87,88,89,91,98,99),
            new(0,"Punto cardinal","+8 de daño base",55,3,4,30,32,33,51,112,1,8,39,57),
            new(56,"Compás perfecto","Crítico seguro cada tres disparos",1,37,55,58,97,117,119),
            new(51,"Vista de águila","+60 % contra el último rival",3,32,44,50,52,95,106,108,39,8,63),
            new(46,"Sierra de jade","Cada aguja atraviesa un rival más",4,6,7,8,25,45,3,1,117),
            new(40,"Costura en abanico","Abanico en cada disparo",6,4,7,25,45,46,41,42),
            new(45,"Carambola","Daño doble después de rebotar",8,4,6,25,46,7),
            new(93,"Transfusión","Cada crítico cura 2 por nivel",15,35,74,85,86,90,92,98),
            new(80,"Vendaval","La velocidad extra dura el doble",18,9,28,47,53,81,83),
            new(19,"Gato de fuego","Cada retorno lanza una onda de 200",94,20,22,84,87,92,96),
            new(96,"Deuda saldada","La balanza no resta vida máxima",20,19,22,84,85,87,94),
            new(21,"Aurora","+12 de daño base a plena vida",95,17,35,85,86,89,98),
            new(22,"Luna acorazada","Una barrera al bajar del 50 %",87,16,17,23,84,88,91,99),
            new(72,"Zarzal","Duplica el daño de la seta",23,13,26,70,71,73,74,84,79),
            new(44,"Vigía imantado","El rayo se activa cada dos disparos",25,3,32,51,106,108,79,77,57),
            new(53,"Paso de baile","El bono de daño dura 3 s",28,9,18,27,47,80,81,83),
            new(103,"Camada","La sombra ataca dos veces",29,100,101,102,104,106,107),
            new(88,"Usurpación","+10 de daño base contra guardianes",30,51,52,55,95,112),
            new(31,"Buena estrella","Una legendaria al vencer a un guardián",113,48,110,111,112,114),
            new(106,"Hilo de cometa","La cometa golpea incluso en reposo",32,3,44,51,57,108),
            new(116,"Toque de queda","El golpe inicial duplica su daño",33,10,14,38,58,76,115,77,79,63,117),
            new(107,"Alas de plata","La polilla cubre 6 metros",34,17,27,67,78,89,99),
            new(92,"Manantial","La fuente se activa dos veces",35,15,19,85,86,90,94,98),
            new(37,"Ritmo de taller","El engranaje se activa cada dos tiros",117,1,55,56,58,97,119,39),
            new(108,"Lluvia astral","El cometa también golpea al más cercano",38,29,44,64,104,106,109),
            new(41,"Cruz del sur","El disparo trasero alcanza el 125 %",42,5,40,43,54,59,102,118),
            new(43,"Vórtice","La corona se activa cada dos tiros",59,5,7,40,41,42,54,102,118,8,1),
            new(47,"Equilibrio","+15 % de daño en todo momento",57,18,28,53,80,81,106),
            new(52,"Juicio final","El remate funciona hasta el 40 %",48,2,30,33,39,51,56,93),
            new(105,"Espectro","Ambas fases están siempre activas",49,20,21,22,38,84,95),
            new(50,"Embiste","Al perder vida lanza 8 agujas",84,16,22,23,78,87,99),
            new(118,"Verbena","La fiesta se activa cada tres bajas",54,7,43,58,59,102,115),
            new(115,"Resonancia","El arpa alcanza 7 metros",58,10,14,26,27,38,116,118),
            new(60,"Ascua negra","+10 de daño de quemadura por segundo",63,10,36,49,61,62,64),
            new(62,"Aceite ardiente","El farol alcanza 6 metros",61,10,36,49,60,63,64),
            new(64,"Choque térmico","El draco también enfría",69,12,24,49,65,66,67,68),
            new(65,"Cero absoluto","La escarcha reduce otro 20 % la velocidad",68,12,24,49,66,67,69,97),
            new(67,"Deshielo","La rana emite su onda en toda la zona visible",66,9,24,27,65,68,69),
            new(70,"Dosis letal","+12 de daño de veneno por segundo",73,13,26,49,71,72,74),
            new(71,"Plaga","El caldero cubre 6 metros",74,13,26,49,70,72,73,63),
            new(75,"Acorde eléctrico","Rayo cada dos disparos",77,11,34,44,76,78,79),
            new(76,"Tempestad","La nube descarga cada 1,5 s",79,11,34,44,75,77,78,117),
            new(78,"Coraza eléctrica","El plasma hace el doble de daño",99,16,17,23,82,88,89),
            new(82,"Paso fantasmal","Una barrera cada dos esquivas",81,9,18,27,28,53,80,83),
            new(83,"Paso seguro","Protección extra de 0,25 s al esquivar",91,9,16,17,28,80,81,82),
            new(86,"Ambrosía","La miel cura el doble",85,15,35,74,90,92,93,98),
            new(89,"Arrecife","Una barrera extra al empezar",98,16,17,82,87,88,99),
            new(90,"Puntada lenta","El alfiletero cura cada tres bajas",97,15,35,86,92,93,98),
            new(100,"Bosque vivo","El gorrión también golpea al más débil",101,29,102,103,104,106,107),
            new(102,"Vuelo real","El molino lanza 8 agujas",104,29,43,54,59,100,101,103),
            new(109,"Horizonte","El pozo explota en 6 metros",119,12,38,66,97,105,108,77),
            new(110,"Tesoro","Cada renovación cura 10 de vida",112,31,48,111,113,114),
            new(114,"Destino","Dos deseos legendarios adicionales",111,31,48,110,112,113)
        };
    }

    public sealed partial class NoriaRun
    {
        readonly int[] levels=new int[Relic.All.Length],draft=new int[3];
        readonly Random loot,roll;
        public int Level(int id)=>levels[id];
        public int Card(int slot)=>Choosing?draft[slot]:-1;
        public bool Choosing=>State==NoriaState.Rest;
        public int Picks{get;private set;}
        public int Shields{get;private set;}
        public bool Revived{get;private set;}
        public int MaxHP=>(levels[20]>0?50:100)+10*levels[85]-(Link(17)?0:20*levels[96]);
        public int Crit=>5+9*levels[2]+4*levels[31]+3*levels[39]+6*levels[113];
        public string NeedleCount=>Needles==1?"1 aguja":Needles+" agujas";
        public string PickCount=>Picks==1?"1 reliquia":Picks+" reliquias";
        public int ActiveSource(int reaction)=>Relic.Links[reaction].Source;
        public int ActivePartner(int reaction){
            foreach(var id in Relic.Links[reaction].Triggers)if(levels[id]>0)return id;
            return -1;
        }
        public int Needles=>1+2*levels[5]+(Link(0)?2:0);
        public float DodgeTime=>1.1f-.12f*levels[9];
        public float BaseHit=>20+(Link(18)&&Health>=MaxHP?12:0)+4*levels[0]+2*(levels[3]+levels[4]+levels[110])+levels[63]+levels[68]+levels[73]+9*levels[96]+(Link(8)?8:0)+levels[55]*(1+4*Math.Min(3,Cleared/10));
        readonly bool[] active=new bool[Relic.Links.Length];
        readonly int[] preview=new int[Relic.All.Length],potential=new int[Relic.All.Length],partners=new int[Relic.All.Length];
        readonly bool[] involved=new bool[Relic.All.Length];
        public int LastReaction {get;private set;}=-1;
        public int NewReactions {get;private set;}
        public int LastPartner {get;private set;}=-1;
        public bool Link(int i)=>active[i];
        public int Preview(int id)=>preview[id];
        public bool Paired(int id)=>involved[id];
        public bool Completes(int id)=>levels[id]==0&&potential[id]>0;
        public int Partner(int id)=>partners[id];
        public int Synergies {get;private set;}
        public int Rerolls{get;private set;}=3;
        public int Wishes{get;private set;}
        void Reactions(int taken=-1){
            Array.Clear(involved,0,involved.Length);
            Array.Clear(potential,0,potential.Length);
            for(int j=0;j<preview.Length;j++){preview[j]=-1;partners[j]=-1;}
            Synergies=NewReactions=0;LastReaction=LastPartner=-1;
            for(int i=0;i<Relic.Links.Length;i++){
                var link=Relic.Links[i];int a=link.Source;
                bool found=false;
                foreach(int b in link.Triggers)if(levels[b]>0){
                    if(levels[a]>0){
                        involved[a]=involved[b]=true;
                        if(preview[a]<0){preview[a]=i;partners[a]=b;}
                        if(preview[b]<0){preview[b]=i;partners[b]=a;}
                        if(!found&&!active[i]){
                            if(LastReaction<0){LastReaction=i;LastPartner=taken==a?b:a;}
                            NewReactions++;
                        }
                    }
                    found=true;
                }
                active[i]=levels[a]>0&&found;
                if(active[i]){Synergies++;continue;}
                if(found){
                    potential[a]++;
                    if(preview[a]<0){preview[a]=i;foreach(var b in link.Triggers)if(levels[b]>0){partners[a]=b;break;}}
                }else if(levels[a]>0)foreach(int b in link.Triggers){
                    potential[b]++;
                    if(preview[b]<0){preview[b]=i;partners[b]=a;}
                }
            }
        }
        public string Hint(int id){
            int i=preview[id];
            if(i<0)return Relic.Affinity(id);
            var link=Relic.Links[i];
            return (Completes(id)?"Activa ":"")+link.Name+(potential[id]>1?" +"+(potential[id]-1):"")+" · "+link.Text;
        }
        bool Starter(int id)=>id is 5 or 7 or 10 or 11 or 13 or 14 or 25 or 27 or 36 or 40 or 41 or 42 or 43 or 58 or 59 or 62 or 64 or 69 or 71 or 75 or 100 or 101 or 102 or 103 or 108;
        void Offer(int[] skip=null)
        {
            for(int slot=0;slot<3;slot++){
                int minimum=slot==0?(Wishes>0||BossReward&&Link(25)?3:BossReward?2:Wave%5==0?1:0):0;
                bool seek=slot==1&&(Wave%4==0||levels[111]>0&&Wave%3==0);
                int chosen=-1;
                for(int pass=0;chosen<0&&pass<5;pass++){
                    int total=0;
                    for(int id=0;id<levels.Length;id++){
                        var item=Relic.All[id];
                        if(levels[id]>=item.Max||slot>0&&id==draft[0]||slot>1&&id==draft[1])continue;
                        if(skip!=null&&Array.IndexOf(skip,id)>=0)continue;
                        if((Wave==66&&id==111)||(Wave>63&&id==114))continue;
                        if(Wave==1&&slot==0&&!Starter(id))continue;
                        if(item.Rarity<Math.Max(0,minimum-pass))continue;
                        if(seek&&pass==0&&!Completes(id))continue;
                        int luck=levels[31];
                        int weight=item.Rarity switch{0=>75,1=>40+luck*6,2=>16+luck*4+levels[113]*14,_=>4+luck*2+levels[113]*5};
                        if(levels[id]>0)weight=weight*2;
                        if(Completes(id))weight+=weight/3;
                        total+=weight;
                        if(loot.Next(total)<weight)chosen=id;
                    }
                }
                if(chosen<0)throw new InvalidOperationException("No quedan opciones");
                draft[slot]=chosen;
            }
        }
        public bool Reroll(){
            if(disposed||!Choosing||Rerolls<=0)return false;
            Offer((int[])draft.Clone());Rerolls--;
            if(Link(58))Heal(10);
            return true;
        }
        void Take(int id)
        {
            if(Wishes>0)Wishes--;
            bool destiny=Link(59);
            levels[id]++;Picks++;
            Reactions(id);
            if(id==20||id==35||id==85||id==96)
                Heal(id==35?16:id==85?10:0);
            if(id==110||id==114)Rerolls+=2;
            if(id==111||id==112)Rerolls++;
            if(id==114)Wishes+=3;
            if(!destiny&&Link(59))Wishes+=2;
        }
        public bool Choose(int slot)
        {
            if(disposed||!Choosing||slot<0||slot>2)return false;
            int id=draft[slot];
            if(levels[id]>=Relic.All[id].Max)return false;
            Take(id);
            Prepare();
            return true;
        }
        float healPool;
        public int HealingLeft=>(int)Math.Ceiling(healPool);
        void Heal(float value)
        {
            if(World.Defeated)return;
            if(State==NoriaState.Combat&&value>0){
                value=Math.Min(value,healPool);
                healPool-=Math.Min(value,Math.Max(0,MaxHP-World.Integrity.Value));
            }
            if(value>0&&Health<MaxHP)HealFlash=PlayTime;
            World.Integrity.NoriaHeal(value,MaxHP);
            World.Player.Health=World.Integrity.Value;
        }
        public string BossName=>NameFor(Wave);
        bool BossReward=>!TimedOut&&guardianDrops>0;
        void ReadyRelics()
        {
            healPool=20;
            World.ConfigureExpedition(false,true,levels[6]>0,false,levels[7]>0);
            World.Needle.NoriaRecovery=.56f-levels[1]*.07f;
            Shields=levels[17]+(Link(7)?1:0);
            pulse=1.6f;wisp=1.2f;star=2.4f;shots=0;
            effects.Clear();events.Clear();BeginBeat();
        }
        public sealed class Flash
        {
            public V From,To;public int Style;public float End,Radius;
        }
        readonly List<Flash> effects=new List<Flash>();
        public IReadOnlyList<Flash> Effects=>effects;
        void Fx(V from,V to,int style,float radius=0)
        {
            if(effects.Count<70)effects.Add(new Flash{From=from,To=to,Style=style,Radius=radius,End=PlayTime+.25f});
        }
        readonly Queue<(Entry target,int kind,V point)> events=new();
        float pulse,wisp,star;
        int shots;
        internal float WalkRate=>1+.08f*levels[18]+(PlayTime-lastDash<(Link(15)?3:1.5f)?.25f*levels[80]:0);
        internal float DashDistance=>1.5f+.35f*levels[28];
        internal float Hurt(float damage)
        {
            if(World.Invulnerable||World.Integrity.Protection>0||World.Defeated)return damage;
            if(Shields>0){Aegis();return 0;}
            damage*=(1+Math.Max(0,Wave-8)*.012f)*(1-.1f*levels[16]);
            if(Health<=MaxHP*.5f)damage*=1-.15f*levels[87];
            if(levels[105]>0&&Dark)damage*=.5f;
            return levels[99]>0?Math.Min(5,damage):damage;
        }
        internal void Modify(Projectile s)
        {
            if(!s.Own)return;
            s.PiercesRemaining=levels[6]+(Link(11)?1:0);s.BouncesRemaining+=levels[45];s.Remaining+=2*levels[45];s.SureCrit=shots>0&&levels[56]>0&&(shots==1||shots%(Link(9)?3:6)==0);
        }
        internal void Track(Projectile s,float dt)
        {
            if(s.Team==Team.Enemy){TraceShots(s,dt);return;}
            if(!s.Own||levels[25]==0)return;
            var foe=Nearest(s.Position,8,null,null,s);
            if(foe==null)return;
            var delta=(foe.Actor.Position-s.Position).normalized;
            float angle=(float)(Math.Atan2(s.Direction.x*delta.y-s.Direction.y*delta.x,V.Dot(s.Direction,delta))*180/Math.PI);
            float k=65*levels[25]*dt;
            s.Direction=V.Rotate(s.Direction,N.Clamp(angle,-k,k));
        }
        internal float Damage(Projectile s,Combatant a)
        {
            if(!s.Own)return s.Damage;
            float factor=1+Extra(s,a);
            if(levels[33]>0)foreach(var e in entries)if(e.Actor==a&&a.Health==e.Maximum){factor+=.35f*levels[33];break;}
            if(IsGuardian(a))factor+=.35f*levels[30];
            if(World.Integrity.Value>=MaxHP*.8f)factor+=.2f*levels[21];
            if(World.Integrity.Value<=MaxHP*.5f)factor+=.4f*levels[22];
            if(V.Distance(World.Player.Position,a.Position)>5)factor+=.25f*levels[32];
            factor+=levels[8]*.25f*(CombatWorld.SurfaceRicochetLimit+levels[45]-s.BouncesRemaining);
            if(s.SureCrit||roll.Next(100)<Crit){
                if(levels[93]>0&&(Link(14)||roll.Next(5)==0))Heal(2*levels[93]);
                factor*=2+.5f*levels[39];
                if(Link(5))Heal(1);
                Fx(a.Position,default,4,.67f);
            }
            return FinishHit(s,a,factor);
        }
        internal void Shoot()
        {
            shots++;
            float damage=BaseHit*(shots%(Link(30)?2:3)==0?1+.5f*levels[37]:1);
            Multi(damage);
            for(int i=0;i<Needles;i++){
                int side=i==0?0:((i+1)/2)*(i%2==0?1:-1);
                World.CastNoria(V.Rotate(World.NeedleDirection,side*7),damage*(i==0?1:.65f),1+levels[4]*.2f,levels[3]);
            }
        }
        Entry Nearest(V point,float range,Entry avoid=null,Entry skip=null,Projectile shot=null)
        {
            Entry best=null;
            foreach(var e in entries){
                if(e==avoid||e==skip||!e.Actor.Alive||shot!=null&&shot.HitTargets.Contains(e.Actor.Id))continue;
                float dist=V.Distance(point,e.Actor.Position);
                if(dist>range||!Floor.Visible(point,e.Actor.Position))continue;
                range=dist;best=e;
            }
            return best;
        }
        internal void Hit(Combatant actor)
        {
            foreach(var e in entries)if(e.Actor==actor){events.Enqueue((e,0,actor.Position));break;}
        }
        // Only direct shots can split. All hit carriers share elements. Secondary reactions
        // do not enqueue another hit or another explosion during a projectile sweep.
        internal Projectile Shard(Projectile parent,int side,long id){
            var shard=new Projectile(parent.Position,V.Rotate(parent.Direction,side*44),
                9.5f*(1+levels[4]*.2f),4.5f+levels[3],8,Team.Player,id,true)
                {SplinterParent=parent.Execution,SurfaceRicochet=true,BouncesRemaining=CombatWorld.SurfaceRicochetLimit};
            Modify(shard);
            shard.SplitsOnHit=false;
            return shard;
        }
        public bool HasFire=>levels[36]+levels[60]+levels[49]>0;
        public bool HasVenom=>levels[13]+levels[70]+levels[74]+levels[49]>0;
        public bool HasFrost=>levels[24]+levels[65]+levels[49]>0;
        void Infuse(Entry e){
            if(HasFire)Apply(ElementType.Fire,e);
            if(HasVenom)Apply(ElementType.Poison,e);
            if(HasFrost)Apply(ElementType.Ice,e);
        }
        float EchoDamage(float raw){
            if(raw<=0)return 0;
            float boosted=raw*(1+Math.Min(.8f,(BaseHit-20)*.012f));
            return Crit>5&&roll.Next(100)<Crit?boosted*(1.5f+.25f*levels[39]):boosted;
        }
        void RingDamage(V p,float range,float damage,int style,Entry skip=null)
        {
            Fx(p,default,style,range);
            foreach(var e in entries){
                var a=e.Actor;
                if(e==skip||!a.Alive||V.Distance(p,a.Position)>range||!Floor.Visible(p,a.Position))continue;
                Infuse(e);
                if(style==0&&Link(1))e.Burn=PlayTime+2.01f;
                if(style==2&&Link(3))e.Poison=PlayTime+3.01f;
                World.DamageEnemy(a,EchoDamage(damage));
            }
        }
        void Bolt(Entry e,V p,float damage)
        {
            if(e==null)return;
            Infuse(e);
            bool frozen=e.Chill>PlayTime;
            Fx(p,e.Actor.Position,frozen?5:1);
            World.DamageEnemy(e.Actor,EchoDamage(damage)*(1+.30f*levels[77])*(frozen?1.35f:1));
            if(levels[10]>0)RingDamage(e.Actor.Position,2.1f,4*levels[10],0,e);
        }
        internal float Slow(Entry e)
        {
            float v=V.Distance(World.Player.Position,e.Actor.Position)<5?1-.15f*levels[12]:1;
            float frost=.20f*levels[24]+.12f*levels[65]+(Link(43)?.20f:0);
            if(e.Chill>PlayTime)v*=Math.Max(.15f,1-Math.Max(levels[66]>0?.4f:frost>0?0:.15f,frost));
            return v;
        }
        void Resolve(float dt)
        {
            var p=World.Player.Position;
            for(int i=effects.Count-1;i>=0;i--)if(effects[i].End<=PlayTime)effects.RemoveAt(i);
            if(World.Defeated&&!Rise(p))return;
            Beats(dt);
            foreach(var e in entries){
                if(!e.Actor.Alive)continue;
                if(e.Burn>PlayTime&&e.Poison>PlayTime&&PlayTime>=e.ReactAt){
                    e.ReactAt=PlayTime+1.35f;
                    // A single small blast. It cannot start a second combustion on the same tick.
                    Fx(e.Actor.Position,default,6,1.85f);
                    foreach(var near in entries)if(near.Actor.Alive&&(near.Actor.Position-e.Actor.Position).sqrMagnitude<=3.4225f&&
                        (near==e||Floor.Visible(near.Actor.Position,e.Actor.Position)))
                        World.DamageEnemy(near.Actor,near==e?13:7);
                }
                if(e.Burn>PlayTime||e.Poison>PlayTime){
                    e.Tick-=dt;
                    if(e.Tick<=0){
                        e.Tick+=.5f;
                        float dmg=(e.Burn>PlayTime?BurnPower*.5f:0)+(e.Poison>PlayTime?PoisonPower*.5f:0);
                        World.DamageEnemy(e.Actor,dmg);
                    }
                }else e.Tick=.48f;
            }
            if(levels[14]>0&&(pulse-=dt*Tempo)<=0){pulse+=3;RingDamage(p,Link(6)?6:4,18*levels[14],3);}
            if(levels[29]>0&&(wisp-=dt*Tempo)<=0){wisp+=1.2f;var foe=Nearest(p,18);Bolt(foe,p+new V(.54f,.3f),21);Bolt(foe?.Actor.Alive==true?foe:Nearest(p,18),p-new V(.54f,-.3f),21);}
            if(levels[38]>0&&(star-=dt*Tempo)<=0){
                Entry strongest=null;
                foreach(var e in entries)if(e.Actor.Alive&&Floor.Visible(p,e.Actor.Position)&&(strongest==null||strongest.Actor.Health<e.Actor.Health))strongest=e;
                if(strongest!=null){star+=4;RingDamage(strongest.Actor.Position,2.8f,65,4);}
            }
            // Resolve each impact and death exactly once, after the sweep.
            while(events.Count>0){
                var (e,kind,at)=events.Dequeue();
                if(kind==1){
                    OnEnemyFall(e);OnFall(e,at);
                    if(levels[15]>0)Heal(levels[15]);
                    if(levels[26]>0)RingDamage(at,Link(3)?4:3,20*levels[26],2);
                }else if(kind==4){OnLoss(at,true);}else if(kind==2){
                    OnLoss(at,false);
                    if(levels[23]>0)RingDamage(at,6,30*levels[23],2);
                }else if(kind==3){
                    DashBeat(at);
                    if(levels[27]>0)RingDamage(at,3,18*levels[27]*(Link(4)?2:1),1);
                    if(levels[34]>0)foreach(var shot in World.Projectiles)
                        if(shot.Team==Team.Enemy&&shot.Active&&V.Distance(at,shot.Position)<3&&Floor.Visible(at,shot.Position)){
                            shot.Stop();Bolt(Nearest(shot.Position,15),shot.Position,16*levels[34]);
                        }
                }else{
                    OnNeedle(e,at);
                    if(levels[10]>0)RingDamage(at,Link(1)?3.45f:2.6f,9*levels[10],0,e);
                    if(levels[11]>0){
                        Entry next=Nearest(at,5,e);
                        Bolt(next,at,12*levels[11]);
                        if(next!=null&&Link(2))Bolt(Nearest(next.Actor.Position,5,next,e),next.Actor.Position,12*levels[11]);
                    }
                }
            }
        }
    }
    public sealed partial class CombatWorld
    {
        internal NoriaRun Noria;
        internal void CastNoria(V direction,float damage,float speed,int distance)
        {
            var shot=AddProjectile(Player.Position,direction,ThrownNeedleSpeed*speed,SurfaceRicochetRange+3*distance,damage,Team.Player,true,true);
            shot.SplitsOnHit=SplinterSpool;
            Noria.Modify(shot);
        }
    }
}