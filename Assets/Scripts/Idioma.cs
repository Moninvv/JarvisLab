using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;

/// Español e inglés. Los nombres internos (y los archivos guardados) son siempre los mismos: aquí solo cambia lo que se lee.
/// Para añadir un texto: L("español", "english"). Para otra pieza, color o ejemplo: una línea en Tabla.
public static class Idioma
{
    static bool? ingles;
    /// Solo para la autoprueba: no toca la preferencia guardada.
    public static bool? Forzado;

    public static bool Ingles
    {
        get => Forzado ?? (ingles ??= PlayerPrefs.GetInt("idioma", 0) == 1);
        set { ingles = value; PlayerPrefs.SetInt("idioma", value ? 1 : 0); PlayerPrefs.Save(); }
    }

    public static string L(string es, string en) => Ingles ? en : es;

    // interno | español | inglés | otras formas de pedirlo (sin tildes, separadas por ;)
    const string Tabla = @"
cubo|cubo|cube|bloque;block
esfera|esfera|sphere|bola;pelota;ball
cilindro|cilindro|cylinder
capsula|cápsula|capsule
cono|cono|cone
piramide|pirámide|pyramid
prisma|prisma|prism|tejado;techo;roof
hexagono|hexágono|hexagon
cupula|cúpula|dome
tubo|tubo|tube|tuberia;pipe
anillo|anillo|ring|aro
estrella|estrella|star
rampa|rampa|ramp
tabla|tabla|plank|tablon;board
muro|muro|wall|pared
viga|viga|beam
columna|columna|column|pilar;pillar
arco|arco|arch
escalera|escalera|stairs
ventana|ventana|window
puerta|puerta|door
valla|valla|fence|cerca
rueda|rueda|wheel|llanta
todoterreno|rueda todoterreno|off-road wheel|llanta todoterreno;rueda grande;big wheel
ala|ala|wing
cabina|cabina|cockpit
asiento|asiento|seat
volante|volante|steering wheel
propulsor|propulsor|thruster|motor de cohete;rocket engine
helice|hélice|propeller
globo|globo|balloon
iman|imán|magnet
ventilador|ventilador|fan
estabilizador|estabilizador|stabilizer
flotador|flotador|hover pad
trampolin|trampolín|trampoline|cama elastica
cinta|cinta transportadora|conveyor belt|cinta;conveyor
canon|cañón|cannon
explosivo|dinamita|dynamite|explosivo;tnt;explosive
engranaje|engranaje|gear
luz|luz|light|lampara;lamp
neon|neón|neon light|neon
barril|barril|barrel
caja|caja|crate|box
trafico|cono de tráfico|traffic cone
silla|silla|chair
mesa|mesa|table
arbol|árbol|tree
bandera|bandera|flag
diana|diana|target
muneco|muñeco|dummy|persona;person
madera|madera|wood|wooden
metal|metal|metal
goma|goma|rubber
plastico|plástico|plastic
piedra|piedra|stone
hielo|hielo|ice
espuma|espuma|foam
rebote|rebote|bouncy
cristal|cristal|glass|vidrio
ladrillo|ladrillo|brick
hormigon|hormigón|concrete|concreto
carbono|carbono|carbon fiber
oro|oro|solid gold
propio|propio|default
rojo|rojo|red
azul|azul|blue
verde|verde|green
amarillo|amarillo|yellow
naranja|naranja|orange
morado|morado|purple
rosa|rosa|pink
negro|negro|black
blanco|blanco|white
gris|gris|gray|grey
cian|cian|cyan
marron|marrón|brown
dorado|dorado|gold|golden
fijo|fijo|fixed
bisagra|bisagra|hinge
motor|motor|motor
resorte|resorte|spring
cuerda|cuerda|rope
piston|pistón|piston|un piston
siempre|siempre|always
avance|avance (W/S)|forward (W/S)
giro|giro (A/D)|turn (A/D)
izquierda|lado izquierdo|left side
derecha|lado derecho|right side
espacio|Espacio|Space
oscila|oscila|swing
apagado|apagado|off
coche|coche|car|carro;auto;automovil
camion|camión|truck
monster|monster truck|monster truck|monster
carreras|coche de carreras|race car|carro de carreras;formula 1;f1
buggy|buggy|buggy
tanque|tanque|tank
montacargas|montacargas|forklift
robot|robot|robot
salto|salto acrobático|stunt jump|acrobacia;acrobacias;stunt
F-35|F-35|F-35|f35;f 35;avion;avion f-35;avion como el f-35;avion como un f-35;plane;airplane;jet;fighter jet
avioneta|avioneta|propeller plane|small plane
nave|nave espacial|spaceship|nave;space ship;starfighter
helicoptero|helicóptero|helicopter
cohete|cohete|rocket
dron|dron|drone
ovni|ovni|UFO|platillo volador;flying saucer
aerodeslizador|aerodeslizador|hovercraft
aerostatico|globo aerostático|hot air balloon
grua|grúa|crane
ascensor|ascensor|elevator|elevador;lift
noria|noria|Ferris wheel|rueda de la fortuna
carrusel|carrusel|carousel|merry-go-round
molino|molino|windmill
fabrica|fábrica|factory
engranajes|engranajes|gears
catapulta|catapulta|catapult
castillo|castillo|castle
demolicion|bola de demolición|wrecking ball|demolicion
dinamita|barriles explosivos|explosive barrels|explosion
bolos|bolos|bowling|boliche
domino|dominó|dominoes|domino
canicas|carrera de canicas|marble run|canicas;marbles
trampolines|trampolines|trampolines
balancin|balancín|seesaw|sube y baja
columpio|columpio|swing set|swing
pendulo|péndulo|pendulum
puente|puente|bridge
torre|torre|tower
casa|casa|house";

    class Nombre { public string es, en; public string[] formas; }
    static readonly Dictionary<string, Nombre> nombres = Tabla.Split('\n').Select(l => l.Trim().Split('|')).Where(p => p.Length >= 3).ToDictionary(p => p[0], p => new Nombre
    {
        es = p[1], en = p[2],
        formas = new[] { p[0], p[1], p[2] }.Concat(p.Length > 3 ? p[3].Split(';') : new string[0]).Select(Normal).Distinct().ToArray(),
    });

    /// Nombre visible de una pieza, material, color, unión, control o ejemplo.
    public static string N(string id) => id != null && nombres.TryGetValue(id, out var n) ? Ingles ? n.en : n.es : id;
    public static bool Tiene(string id) => nombres.ContainsKey(id);

    // Partes de los ejemplos que no son también una pieza o un ejemplo.
    const string Partes = "acrobata acrobat;aleron wing;aleta fin;almena battlement;antena antenna;arma gun;aro hoop;aspas sails;aviso warning;barra bar;base base;boca mouth;bola ball;bolo pin;borde edge;brazo arm;burbuja bubble;cabeza head;canica marble;capo hood;carga load;carril rail;carroceria body;casco hull;cesta basket;chasis chassis;chatarra scrap;chimenea chimney;cola tail;contrapeso counterweight;cuello neck;deriva fin;dintel lintel;disco disc;dueno owner;eje axle;elevador lifter;empuje thruster;entrada intake;escape exhaust;escotilla hatch;falda skirt;faro headlight;farol lamp;ficha domino;flecha arrow;flota hover;fondo back;franja stripe;frente front;fuselaje fuselage;gancho hook;giro gyro;guardabarros fender;guia guide;hombro shoulder;horquilla fork;lado side;ladrillo brick;larguero stringer;lomo spine;maleta suitcase;mando console;mano hand;marciano alien;mastil mast;morro nose;nina girl;nino boy;nucleo core;obrero worker;ojo eye;bloque block;pared wall;pilar pillar;toldo awning;palo pole;panel panel;panza belly;parabrisas windshield;parachoques bumper;pasajero passenger;pata leg;patin skid;pecho chest;pelota ball;piedra stone;piso floor;pista track;placa plate;plataforma platform;polea pulley;ponton sidepod;poste post;proa bow;proyectil projectile;punta tip;quemador burner;radio spoke;rayo beam;remolque trailer;rey king;rotor rotor;sensor sensor;soporte support;suelo floor;tapa lid;techo roof;tejado roof;timon stabilizer;tirante rod;tnt dynamite;tobera nozzle;toma intake;tope stop;torso torso;una tine;valiente daredevil;vela sail;ventanal windshield;viajero traveler;vidrio glass;visera visor";
    static readonly Dictionary<string, string> partes = Partes.Split(';').Select(x => x.Split(' ')).ToDictionary(x => x[0], x => x[1]);

    static string Traducido(string w) => nombres.TryGetValue(w, out var x) ? x.en : partes.TryGetValue(w, out var y) ? y : null;

    /// Nombre visible de una pieza puesta: traduce los automáticos y los de los ejemplos; los de la persona se quedan como están.
    public static string Id(string id)
    {
        if (Ingles)
        {
            // Nombre conocido y, detrás, números y lado: rueda_if, rueda0i, barra_f-1, pata-1-1.
            var e = Regex.Match(id ?? "", @"^([a-z]+?)((?:[idft]{1,2})?(?:_[a-z]{1,2}|_?-?\d+[idft]{0,2})*)$");
            string w = e.Groups[1].Value, resto = e.Groups[2].Value, n = Traducido(w);
            if (n == null)
            {
                var entero = Regex.Match(id ?? "", "^[a-z]+").Value;    // las letras del lado pueden ser parte del nombre
                n = Traducido(entero); if (n == null) return id;
                // Dos nombres conocidos seguidos: rotor_cola, luz_arco_a.
                var trozos = id.Split('_');
                if (trozos.Length > 1 && Traducido(trozos[1]) != null && trozos.All(x => Traducido(x) != null || Regex.IsMatch(x, @"^([a-z]{1,2}|\d+)$"))) return string.Join(" ", trozos.Select(x => Traducido(x) ?? x));
                resto = id.Substring(entero.Length);
                if (!Regex.IsMatch(resto, @"^(?:_[a-z]{1,2}|_?-?\d+[idft]{0,2})*$")) return id;
            }
            // i, d, f, t: izquierda, derecha, frente y trasera
            var partesResto = Regex.Matches(resto, @"-?\d+|[a-z]+").Select(m => Regex.IsMatch(m.Value, "^[idft]{1,2}$") ? m.Value.Replace('i', 'L').Replace('d', 'R').Replace('f', 'F').Replace('t', 'B') : m.Value);
            return string.Join(" ", new[] { n }.Concat(partesResto));
        }
        var m = Regex.Match(id ?? "", @"^(.+?)(?:_(\d+))?$");
        return m.Success && Catalogo.Tipos.Contains(m.Groups[1].Value) ? N(m.Groups[1].Value) + (m.Groups[2].Success ? " " + m.Groups[2].Value : "") : id;
    }

    /// Minúsculas, sin tildes ni signos de admiración o pregunta.
    public static string Normal(string s)
    {
        var sb = new StringBuilder();
        foreach (var ch in s.ToLowerInvariant().Normalize(NormalizationForm.FormD))
            if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark && ch != '¿' && ch != '¡' && ch != '!' && ch != '?') sb.Append(ch);
        return sb.ToString().Trim(' ', '.', ',');
    }

    // Plural en cualquiera de sus palabras: "ruedas todoterreno", "off-road wheels".
    static string Patron(string forma) => string.Join(@"(?:es|s)?\s+", forma.Split(' ').Select(Regex.Escape)) + "(?:es|s)?";

    /// El que se nombra en la frase, en cualquiera de los dos idiomas; si encajan varios, el nombre más largo.
    public static string Buscar(string frase, IEnumerable<string> ids, string antes = "", bool entera = false)
    {
        string mejor = null; int largo = 0;
        foreach (var id in ids)
            foreach (var f in nombres.TryGetValue(id, out var n) ? n.formas : new[] { Normal(id) })
                if (f.Length > largo && Regex.IsMatch(frase, entera ? $"^{antes}{Patron(f)}$" : $@"(?<![\w-]){antes}{Patron(f)}(?![\w-])")) { mejor = id; largo = f.Length; }
        return mejor;
    }

    /// Para qué sirve, en una línea; "" si se explica solo.
    public static string Descripcion(string id)
    {
        switch (id)
        {
            case "propulsor": return L("Empuja hacia arriba de la pieza y suelta llama.", "Pushes toward its own top and spits fire.");
            case "helice": return L("Gira y empuja, como la de una avioneta.", "Spins and pushes, like on a small plane.");
            case "globo": return L("Tira hacia el cielo.", "Pulls toward the sky.");
            case "iman": return L("Atrae todo lo que sea de metal.", "Attracts anything made of metal.");
            case "ventilador": return L("Sopla lo que tenga delante.", "Blows away what is in front of it.");
            case "estabilizador": return L("Mantiene derecho tu invento.", "Keeps your invention upright.");
            case "flotador": return L("Flota a un metro del suelo. Pon cuatro.", "Hovers a meter above the ground. Use four.");
            case "trampolin": return L("Lanza al aire lo que caiga encima.", "Launches whatever lands on it.");
            case "cinta": return L("Lleva cosas en la dirección de las flechas.", "Carries things where the arrows point.");
            case "canon": return L("Dispara bolas con Espacio.", "Fires cannonballs with Space.");
            case "explosivo": return L("Explota con Espacio.", "Blows up with Space.");
            case "engranaje": return L("Únelo con un motor o una bisagra; dos iguales encajan.", "Attach it with a motor or a hinge; two equal ones mesh.");
            case "ala": return L("Con un propulsor o una hélice, tu invento vuela.", "Add a thruster or propeller and your invention flies.");
            case "rueda": case "todoterreno": return L("Ponla en el lateral de tu invento.", "Place it on the side of your invention.");
            case "luz": return L("Ilumina lo que tenga cerca.", "Lights up what is nearby.");
            case "fijo": return L("Suelda dos piezas.", "Welds two pieces together.");
            case "bisagra": return L("Gira libre, como una puerta.", "Turns freely, like a door.");
            case "motor": return L("Hace girar la segunda pieza.", "Spins the second piece.");
            case "resorte": return L("Un muelle entre las dos.", "A springy link between the two.");
            case "cuerda": return L("No las deja separarse más de lo que están.", "Keeps them from moving farther apart.");
            case "piston": return L("Empuja la segunda pieza hacia arriba.", "Pushes the second piece upward.");
            default: return "";
        }
    }
}
