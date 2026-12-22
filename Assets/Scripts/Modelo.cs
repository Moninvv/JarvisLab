using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;

/// Datos de un invento. Es el mismo formato para el editor, los archivos guardados y Jarvis.
[Serializable]
public class PiezaDatos
{
    public string id;
    public string tipo = "cubo";
    public float[] pos = { 0, 1, 0 };
    public float[] rot = { 0, 0, 0 };
    public float[] tam = { 1, 1, 1 };       // medidas reales en metros
    public string color;                     // "#RRGGBB" o nombre
    public string material = "madera";
    public bool anclada;                     // fija al mundo
    public float masa;                       // kg; 0 = se calcula por volumen y material
    public float potencia;                   // N (propulsor, globo, iman, ventilador) o intensidad (luz)
    public string control = "siempre";

    public PiezaDatos Copia()
    {
        var c = (PiezaDatos)MemberwiseClone();
        c.pos = (float[])pos.Clone(); c.rot = (float[])rot.Clone(); c.tam = (float[])tam.Clone();
        return c;
    }
}

[Serializable]
public class ConexionDatos
{
    public string a;
    public string b;
    public string tipo = "fijo";             // fijo, bisagra, motor, resorte, cuerda, piston
    public float[] punto;                    // mundo, en pose de diseño; null = centro de b
    public float[] eje;                      // mundo, en pose de diseño; null = automático
    public float velocidad = 60;             // rpm (motor) o ciclos/min (piston)
    public float fuerza = 500;               // N·m (motor), N (piston), N/m (resorte)
    public string control = "siempre";
    public float min, max;                   // límites de bisagra en grados (0,0 = libre)
    public float giro;                       // grados máximos de dirección con las flechas (motor o bisagra); 0 = no dirige
    public float recorrido = 0.5f;           // m (piston)
    public float resistencia;                // N para romperse; 0 = irrompible

    public ConexionDatos Copia()
    {
        var c = (ConexionDatos)MemberwiseClone();
        c.punto = (float[])punto?.Clone(); c.eje = (float[])eje?.Clone();
        return c;
    }
}

[Serializable]
public class InventoDatos
{
    public string nombre = "invento";
    public List<PiezaDatos> piezas = new List<PiezaDatos>();
    public List<ConexionDatos> conexiones = new List<ConexionDatos>();
}

public struct InfoMaterial
{
    public float densidad, friccion, rebote, metalico, brillo;
    public Color color;
}

public static class Catalogo
{
    /// Piezas por grupos, tal como salen en el panel.
    public static readonly (string es, string en, string[] tipos)[] Grupos =
    {
        ("Formas", "Shapes", new[] { "cubo", "esfera", "cilindro", "capsula", "cono", "piramide", "prisma", "hexagono", "cupula", "tubo", "anillo", "estrella" }),
        ("Construir", "Building", new[] { "tabla", "muro", "viga", "columna", "arco", "rampa", "escalera", "ventana", "puerta", "valla" }),
        ("Vehículos", "Vehicles", new[] { "rueda", "todoterreno", "ala", "cabina", "asiento", "volante", "propulsor", "helice", "flotador" }),
        ("Máquinas", "Machines", new[] { "engranaje", "cinta", "trampolin", "ventilador", "iman", "globo", "estabilizador", "canon", "explosivo" }),
        ("Objetos", "Objects", new[] { "luz", "neon", "caja", "barril", "mesa", "silla", "arbol", "bandera", "diana", "trafico", "muneco" }),
    };
    public static readonly string[] Tipos = System.Linq.Enumerable.ToArray(System.Linq.Enumerable.SelectMany(Grupos, g => g.tipos));
    public static readonly string[] TiposConexion = { "fijo", "bisagra", "motor", "resorte", "cuerda", "piston" };
    public static readonly string[] Controles =
        { "siempre", "avance", "giro", "izquierda", "derecha", "espacio", "oscila", "apagado" };

    public static readonly Dictionary<string, InfoMaterial> Materiales = new Dictionary<string, InfoMaterial>
    {
        ["madera"]   = M(500, .5f, .15f, 0, .25f, "#B07A45"),
        ["metal"]    = M(2700, .35f, .1f, .85f, .65f, "#9AA7B4"),
        ["goma"]     = M(1100, 1.1f, .6f, 0, .2f, "#2B2E33"),
        ["plastico"] = M(300, .4f, .3f, 0, .6f, "#E8E8E8"),
        ["piedra"]   = M(2600, .7f, .05f, 0, .1f, "#77736B"),
        ["hielo"]    = M(917, .02f, .05f, 0, .9f, "#A9DDF5"),
        ["espuma"]   = M(50, .7f, .4f, 0, .05f, "#F2D974"),
        ["rebote"]   = M(400, .8f, .95f, 0, .5f, "#FF5DA2"),
        ["cristal"]  = M(2500, .3f, .1f, 0, .95f, "#9FD8EE"),
        ["ladrillo"] = M(1900, .7f, .05f, 0, .1f, "#A4523A"),
        ["hormigon"] = M(2400, .7f, .05f, 0, .15f, "#A3A5A6"),
        ["carbono"]  = M(1600, .45f, .1f, .3f, .7f, "#2A2E34"),
        ["oro"]      = M(19300, .4f, .1f, 1, .8f, "#E8B93A"),
    };

    static readonly Dictionary<string, string> Colores = new Dictionary<string, string>
    {
        ["rojo"] = "#E0393E", ["azul"] = "#2F7BFF", ["verde"] = "#35C46A", ["amarillo"] = "#FFD23F", ["naranja"] = "#FF8A2A",
        ["morado"] = "#8E5BFF", ["rosa"] = "#FF6FB5", ["negro"] = "#1C1F24", ["blanco"] = "#F4F6F8", ["gris"] = "#8A929C",
        ["cian"] = "#35E0FF", ["marron"] = "#7A5230", ["dorado"] = "#E6B422",
    };
    public static IEnumerable<string> NombresColor => Colores.Keys;

    static InfoMaterial M(float d, float f, float r, float m, float b, string c)
    {
        ColorUtility.TryParseHtmlString(c, out var col);
        return new InfoMaterial { densidad = d, friccion = f, rebote = r, metalico = m, brillo = b, color = col };
    }

    public static bool Color(string s, out Color c)
    {
        c = UnityEngine.Color.white;
        if (string.IsNullOrEmpty(s)) return false;
        if (Colores.TryGetValue(s.ToLowerInvariant(), out var hex)) s = hex;
        return ColorUtility.TryParseHtmlString(s, out c);
    }

    public static bool EsActivo(string tipo) =>
        EsMotor(tipo) || tipo == "globo" || tipo == "iman" || tipo == "ventilador" || tipo == "estabilizador" || tipo == "luz"
        || tipo == "flotador" || tipo == "trampolin" || tipo == "cinta" || tipo == "canon" || tipo == "explosivo";

    public static bool EsRueda(string tipo) => tipo == "rueda" || tipo == "todoterreno";
    /// Lo que empuja hacia su Y local.
    public static bool EsMotor(string tipo) => tipo == "propulsor" || tipo == "helice";
    /// Piezas redondas alrededor de su Y: un motor o una bisagra las hace girar sobre ese eje.
    public static bool GiraEnY(string tipo) => EsRueda(tipo) || tipo == "cilindro" || tipo == "engranaje" || tipo == "helice" || tipo == "anillo" || tipo == "tubo" || tipo == "hexagono" || tipo == "volante";

    /// Pieza nueva con valores razonables para su tipo.
    public static PiezaDatos Nueva(string tipo)
    {
        var p = new PiezaDatos { tipo = tipo };
        switch (tipo)
        {
            case "rueda": p.tam = new[] { .8f, .3f, .8f }; p.material = "goma"; break;
            case "cilindro": p.tam = new[] { .5f, 1f, .5f }; p.material = "metal"; break;
            case "capsula": p.tam = new[] { .5f, 1.5f, .5f }; p.material = "plastico"; break;
            case "cono": p.tam = new[] { 1f, 1.2f, 1f }; p.material = "plastico"; break;
            case "ala": p.tam = new[] { 2.4f, .12f, 2f }; p.material = "plastico"; p.color = "gris"; break;
            case "rampa": p.tam = new[] { 2f, 1f, 3f }; p.anclada = true; break;
            case "propulsor": p.tam = new[] { .4f, .5f, .4f }; p.material = "metal"; p.potencia = 3000; p.control = "espacio"; p.color = "naranja"; break;
            case "globo": p.tam = new[] { 1f, 1f, 1f }; p.material = "espuma"; p.masa = 1; p.potencia = 400; p.color = "rojo"; break;
            case "iman": p.tam = new[] { .5f, .5f, .5f }; p.material = "metal"; p.potencia = 3000; p.color = "morado"; break;
            case "ventilador": p.tam = new[] { 1f, .25f, 1f }; p.material = "plastico"; p.potencia = 1500; p.color = "cian"; break;
            case "estabilizador": p.tam = new[] { .4f, .2f, .4f }; p.material = "metal"; p.potencia = 2000; p.color = "dorado"; break;
            case "piramide": p.tam = new[] { 1.2f, 1f, 1.2f }; p.material = "piedra"; p.color = "dorado"; break;
            case "prisma": p.tam = new[] { 1.4f, .8f, 1.4f }; p.color = "rojo"; break;
            case "hexagono": p.tam = new[] { 1f, .5f, 1f }; p.material = "metal"; break;
            case "cupula": p.tam = new[] { 1.2f, .6f, 1.2f }; p.material = "plastico"; p.color = "cian"; break;
            case "tubo": p.tam = new[] { .8f, 1.4f, .8f }; p.material = "metal"; break;
            case "anillo": p.tam = new[] { 1.6f, .2f, 1.6f }; p.material = "metal"; p.color = "dorado"; break;
            case "estrella": p.tam = new[] { 1f, 1f, .2f }; p.material = "plastico"; p.color = "amarillo"; break;
            case "tabla": p.tam = new[] { 2f, .1f, .5f }; break;
            case "muro": p.tam = new[] { 3f, 2f, .3f }; p.material = "ladrillo"; break;
            case "viga": p.tam = new[] { .3f, .4f, 3f }; p.material = "metal"; p.color = "naranja"; break;
            case "columna": p.tam = new[] { .6f, 3f, .6f }; p.material = "piedra"; p.color = "blanco"; break;
            case "arco": p.tam = new[] { 3f, 3f, .6f }; p.material = "piedra"; break;
            case "escalera": p.tam = new[] { 1.5f, 1.6f, 2.4f }; p.anclada = true; break;
            case "ventana": p.tam = new[] { 1.2f, 1.2f, .12f }; p.color = "blanco"; break;
            case "puerta": p.tam = new[] { 1f, 2.1f, .1f }; p.color = "marron"; break;
            case "valla": p.tam = new[] { 2f, 1f, .12f }; p.color = "blanco"; break;
            case "todoterreno": p.tam = new[] { 1.4f, .6f, 1.4f }; p.material = "goma"; p.masa = 80; break;
            case "cabina": p.tam = new[] { 1f, .7f, 1.8f }; p.material = "cristal"; p.masa = 40; break;
            case "asiento": p.tam = new[] { .6f, 1f, .6f }; p.material = "plastico"; p.color = "negro"; p.masa = 12; break;
            case "volante": p.tam = new[] { .5f, .08f, .5f }; p.material = "plastico"; p.color = "negro"; p.masa = 3; break;
            case "helice": p.tam = new[] { 1.4f, .2f, 1.4f }; p.material = "plastico"; p.color = "blanco"; p.masa = 10; p.potencia = 2500; p.control = "espacio"; break;
            case "flotador": p.tam = new[] { .8f, .2f, .8f }; p.material = "metal"; p.masa = 15; p.potencia = 2000; break;
            case "engranaje": p.tam = new[] { 1.2f, .2f, 1.2f }; p.material = "metal"; p.color = "dorado"; break;
            case "cinta": p.tam = new[] { 1.2f, .3f, 4f }; p.material = "metal"; p.potencia = 2; p.anclada = true; break;
            case "trampolin": p.tam = new[] { 2f, .4f, 2f }; p.material = "metal"; p.color = "azul"; p.potencia = 9; break;
            case "canon": p.tam = new[] { .5f, 1.6f, .5f }; p.material = "metal"; p.color = "#3A4048"; p.potencia = 30; p.control = "espacio"; break;
            case "explosivo": p.tam = new[] { .4f, .6f, .4f }; p.material = "carbono"; p.color = "rojo"; p.masa = 10; p.potencia = 6000; p.control = "espacio"; break;
            case "neon": p.tam = new[] { .1f, 2f, .1f }; p.material = "plastico"; p.color = "cian"; p.masa = 2; break;
            case "caja": p.tam = new[] { .8f, .8f, .8f }; break;
            case "barril": p.tam = new[] { .7f, 1f, .7f }; p.color = "marron"; p.masa = 60; break;
            case "mesa": p.tam = new[] { 1.6f, .8f, .9f }; p.masa = 25; break;
            case "silla": p.tam = new[] { .5f, 1f, .5f }; p.masa = 6; break;
            case "arbol": p.tam = new[] { 2f, 4f, 2f }; p.color = "verde"; break;
            case "bandera": p.tam = new[] { 1.3f, 2.5f, .06f }; p.material = "plastico"; p.color = "rojo"; p.masa = 5; break;
            case "diana": p.tam = new[] { 1.2f, 1.2f, .12f }; p.color = "rojo"; break;
            case "trafico": p.tam = new[] { .5f, .7f, .5f }; p.material = "plastico"; p.color = "naranja"; p.masa = 4; break;
            case "muneco": p.tam = new[] { .6f, 1.8f, .35f }; p.material = "plastico"; p.color = "naranja"; p.masa = 70; break;
            case "luz": p.tam = new[] { .3f, .3f, .3f }; p.material = "plastico"; p.masa = 1; p.potencia = 6; p.color = "blanco"; break;
        }
        return p;
    }
}

public static class Vec
{
    public static Vector3 V(this float[] a) => new Vector3(a[0], a[1], a[2]);
    public static float[] A(this Vector3 v) => new[] { R(v.x), R(v.y), R(v.z) };
    static float R(float f) => Mathf.Round(f * 1000f) / 1000f;
    public static bool Valido(float[] a)
    {
        if (a == null || a.Length != 3) return false;
        foreach (var f in a) if (float.IsNaN(f) || float.IsInfinity(f) || Mathf.Abs(f) > 5000) return false;
        return true;
    }
    public static T Clonar<T>(T o) => JsonConvert.DeserializeObject<T>(JsonConvert.SerializeObject(o));
}

/// Entradas que mueven motores y propulsores. "Simuladas" permite que Jarvis pruebe un invento sin teclado.
public static class Entrada
{
    public static readonly HashSet<string> Simuladas = new HashSet<string>();
    public static bool TecladoLibre = true;
    /// Al conducir algo, WASD hace lo mismo que las flechas; el resto del tiempo mueve la cámara.
    public static bool Wasd;
    /// Hay un avión en marcha: Q es del avión, no de la cámara.
    public static bool Avion;

    // Teclado y ratón reales; la autoprueba los sustituye.
    public static System.Func<KeyCode, bool> Tecla = Input.GetKey;
    public static System.Func<int, bool> Boton = Input.GetMouseButton;
    public static System.Func<Vector2> Raton = () => Input.mousePosition;

    static float Eje(KeyCode mas, KeyCode menos, KeyCode mas2, KeyCode menos2, string sMas, string sMenos)
    {
        float v = 0;
        if (TecladoLibre && (Tecla(mas) || Wasd && Tecla(mas2)) || Simuladas.Contains(sMas)) v += 1;
        if (TecladoLibre && (Tecla(menos) || Wasd && Tecla(menos2)) || Simuladas.Contains(sMenos)) v -= 1;
        return v;
    }

    public static float Valor(string control)
    {
        float av = Eje(KeyCode.UpArrow, KeyCode.DownArrow, KeyCode.W, KeyCode.S, "adelante", "atras");
        float gi = Eje(KeyCode.RightArrow, KeyCode.LeftArrow, KeyCode.D, KeyCode.A, "derecha", "izquierda");
        switch (control)
        {
            case "avance": return av;
            case "giro": return gi;
            case "izquierda": return Mathf.Clamp(av + gi, -1, 1);
            case "derecha": return Mathf.Clamp(av - gi, -1, 1);
            case "bajar": return Avion && TecladoLibre && Tecla(KeyCode.Q) || Simuladas.Contains("bajar") ? 1 : 0;
            case "espacio": return TecladoLibre && Tecla(KeyCode.Space) || Simuladas.Contains("espacio") ? 1 : 0;
            case "oscila": return Mathf.Sin(Time.fixedTime * Mathf.PI);
            case "apagado": return 0;
            default: return 1;
        }
    }
}
