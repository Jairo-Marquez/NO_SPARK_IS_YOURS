using System.Collections.Generic;
using NoSpark.Operation;
using NoSpark.StageA;
namespace NoSpark.H21Gameplay
{
    public sealed class H21Recipe
    {
        public string Id {get;}
        public string Title {get;}
        public string District {get;}
        public int Seed {get;}
        public EffectKind Law {get;}
        public string Principle {get;}
        public string Solution {get;}
        public string Blocked {get;}
        public bool Research=>H21Ids.Research(Id);
        public bool Contract=>H21Ids.Contract(Id);
        public H21Recipe(string id,string title,string district,int seed,EffectKind law,string principle,string solution,string blocked=null)
        {Id=id;Title=title;District=district;Seed=seed;Law=law;Principle=principle;Solution=solution;Blocked=blocked;}
        public string Equipment=>H21Ids.Advanced(Id)?(Id==H21Ids.Custodian?"Custodia":"Remendadora")+" · Manual/Dardo/Chispa y Paso/Halo/Escarcha. "+Solution:"A "+H21Ids.TriggerA(Id)+" · "+H21Ids.ShapeA(Id)+" · "+H21Ids.EffectA(Id)+"; B "+H21Ids.TriggerB(Id)+" · Halo · "+H21Ids.EffectB(Id)+"; ley "+Law+". Préstamo temporal.";

    }
    public static class H21Catalog
    {
        public static readonly IReadOnlyList<H21Recipe> Recipes=System.Array.AsReadOnly(new[]{
            new H21Recipe(H21Ids.Vivero,"Investigación Vivero 01","vivero",21001,EffectKind.Chispa,"La pareja de conductores comparte carga.","Cede Chispa con el equipo temporal. En la cámara apunta la aguja a un nodo tres veces; espera aviso y arco real. Neutraliza los objetivos de ensayo."),
            new H21Recipe(H21Ids.Foundry,"Investigación Fundición 01","fundicion",21002,EffectKind.Brasa,"La rejilla avisa antes de calentar.","Golpea una rejilla con la Brasa cedida, sal del triángulo y deja completar sus cuatro pulsos. Neutraliza los objetivos de ensayo."),
            new H21Recipe(H21Ids.Reservoir,"Investigación Embalse 01 · prototipo","embalse",21003,EffectKind.Resina,"Una válvula habilitada puede formar un charco real.","Con Resina cedida, dispara a una válvula marcada hasta que se active y se vea el charco. Neutraliza los objetivos de ensayo. Disposición técnica NO_APROBADO como diseño canónico."),
            new H21Recipe(H21Ids.Archive,"Investigación Archivo 01","archivo",21004,EffectKind.Eco,"La placa registra un proyectil original y anuncia su copia.","En la cámara, cruza una placa con la aguja y espera la copia tras 1 s. Una copia nunca carga otra placa."),
            new H21Recipe(H21Ids.Circuit,"Circuito público","vivero",21101,EffectKind.Chispa,"Tres arcos deben alcanzar dos o más enemigos cada uno.","Alinea al menos dos enemigos vivos en la banda de cada arco. Tres descargas válidas; la misma ejecución no vuelve a contar."),
            new H21Recipe(H21Ids.Furnace,"Horno abierto","fundicion",21102,EffectKind.Brasa,"Cede Brasa y enciende cuatro rejillas distintas, dos por sala.","Cada rejilla sólo cuenta una vez al activarse. Repetir pulsos en la misma no aumenta el progreso."),
            new H21Recipe(H21Ids.Winter,"Paso de invierno","embalse",21103,EffectKind.Neutro,"Mantén Paso y Escarcha y completa dos rescates.","Cada rescate exige tres cierres y extracción; matar amenazas es opcional."),
            new H21Recipe(H21Ids.Return,"Mensaje de retorno","archivo",21104,EffectKind.Neutro,"Toca tres sellos en el trayecto real de regreso de Retorno.","Haz pasar la vuelta por tres cuadrados distintos. La ida y repetir el mismo cuadrado no cuentan."),
            new H21Recipe(H21Ids.Guard,"Guardia","",0,EffectKind.Neutro,"Añade una variante élite anunciada.","Un Remachador de Fundición lleva Blindado: 25% menos de daño frontal. Flanquea su escudo anunciado."),
            new H21Recipe(H21Ids.Precision,"Precisión","fundicion",0,EffectKind.Neutro,"Expedición libre posterior a Quietud: máximo una compra de cura.","El precio de 25 y la cura de 30 no cambian. El límite se guarda en ese intento."),
            new H21Recipe(H21Ids.Vivero2,"Investigación Vivero 02","vivero",22001,EffectKind.Impulso,"Los fuelles desplazan sin daño propio.","En la cámara permite que un fuelle anunciado desplace realmente un objetivo. Despeja la cámara. PROPUESTA_NO_APROBADA."),
            new H21Recipe(H21Ids.Foundry2,"Investigación Fundición 02","fundicion",22002,EffectKind.Brasa,"Dos rejillas independientes comparten la ruta.","En la cámara completa los cuatro pulsos de AMBAS rejillas distintas. PROPUESTA_NO_APROBADA."),
            new H21Recipe(H21Ids.Reservoir2,"Investigación Embalse 02","embalse",22003,EffectKind.Resina,"La ruta se abre con cierres y extracción.","Tras dos combates, activa una válvula y completa los tres cierres de rescate; confirma extracción. PROPUESTA_NO_APROBADA."),
            new H21Recipe(H21Ids.Archive2,"Investigación Archivo 02","archivo",22004,EffectKind.Eco,"También se copia el bando enemigo.","Conduce un proyectil del Artillero por una placa y evita su copia tras aviso; despeja la cámara. PROPUESTA_NO_APROBADA."),
            new H21Recipe(H21Ids.Reserve,"Reserva mínima","",22101,EffectKind.Neutro,"Dos distritos con sólo dos espacios de reserva.","Capacidad máxima de dos piezas. Recicla una antes de tomar otra. Vence a Jardinero y Campana."),
            new H21Recipe(H21Ids.Rhythms,"Dos ritmos","vivero",22102,EffectKind.Neutro,"Canal Ritmo y canal Manual utilizados en las dos salas marcadas.","Cada sala exige una activación real de ambos canales y resolver el combate."),
            new H21Recipe(H21Ids.Custodian,"Guardiana del taller","",22103,EffectKind.Neutro,"Custodia, tres desconexiones sucesivas, cura antes de la última.","Custodia prestada. Completa tres desconexiones con extracción y compra la cura real antes de la tercera."),
            new H21Recipe(H21Ids.Routes,"Rutas cruzadas","",22104,EffectKind.Neutro,"Elegir rutas reales con amenazas y recompensas distintas conocidas.","La primera decisión de cada distrito muestra amenazas y la oferta de Lanza o Brasa. Sólo se abre la ruta confirmada."),
            new H21Recipe(H21Ids.Cross,"Cruce","fundicion",0,EffectKind.Neutro,"Un enemigo de otro distrito en dos salas.","Dos Remachadores sustituyen sendos Podadores en Vivero; no aumenta el presupuesto."),
            new H21Recipe(H21Ids.Seed,"Semilla viajera","vivero",23101,EffectKind.Neutro,"Usa Semilla y recoge tres sellos mediante interacción.","Dispara Semilla; mantén E un segundo junto a cada cuadrado. Alejarse o soltar cancela el tiempo de ese sello."),
            new H21Recipe(H21Ids.Echo,"Eco prestado","archivo",23102,EffectKind.Eco,"Cede Eco, registra en tres placas y vence al guardián.","Cede el Eco prestado al llegar al Archivo. Registra las tres placas marcadas con tiros originales y vence al Archivista."),
            new H21Recipe(H21Ids.Common,"Piezas comunes","",23103,EffectKind.Neutro,"Dos distritos completos sin reliquias.","Completa Vivero y Fundición. Las ofertas y el taller no permiten adquirir reliquias."),
            new H21Recipe(H21Ids.City,"La ciudad responde","",23104,EffectKind.Neutro,"Una ley distinta en cada uno de dos distritos completos.","Chispa en Vivero y Escarcha en Fundición. Ambas cesiones se comprueban en el recorrido completo."),
            new H21Recipe(H21Ids.Repair,"Reparación","fundicion",0,EffectKind.Neutro,"Dos combates sustituidos por desconexiones.","Tres interruptores y extracción confirmada; enemigos finitos, guardianes intactos."),
            new H21Recipe(H21Ids.Resonance,"Resonancia","fundicion",0,EffectKind.Neutro,"Reposiciona soportes en intercepciones exigentes.","Los soportes cambian de posición en las salas marcadas. Se mantiene el aviso de cada aparato.")
        });
        public static H21Recipe Find(string id){foreach(var recipe in Recipes)if(recipe.Id==id)return recipe;return null;}
    }
}
