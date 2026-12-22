using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

/// Las herramientas que Jarvis puede usar sobre el taller. Las comparten Claude (API) y la bandeja de archivos.
public static class Acciones
{
    static JObject Esq(string props, params string[] req) => new JObject
    { ["type"] = "object", ["properties"] = JObject.Parse(props), ["required"] = new JArray(req) };

    static string Lista(IEnumerable<string> l) => string.Join(",", l.Select(x => "\"" + x + "\""));

    public static JArray Herramientas()
    {
        const string v3 = "{\"type\":\"array\",\"items\":{\"type\":\"number\"}}";
        string pieza = $@"""id"":{{""type"":""string""}},""tipo"":{{""enum"":[{Lista(Catalogo.Tipos)}]}},""pos"":{v3},""rot"":{v3},""tam"":{v3},
            ""color"":{{""type"":""string""}},""material"":{{""enum"":[{Lista(Catalogo.Materiales.Keys)}]}},""anclada"":{{""type"":""boolean""}},
            ""masa"":{{""type"":""number""}},""potencia"":{{""type"":""number""}},""control"":{{""enum"":[{Lista(Catalogo.Controles)}]}}";
        string con = $@"""a"":{{""type"":""string""}},""b"":{{""type"":""string""}},""tipo"":{{""enum"":[{Lista(Catalogo.TiposConexion)}]}},""punto"":{v3},""eje"":{v3},
            ""velocidad"":{{""type"":""number""}},""fuerza"":{{""type"":""number""}},""control"":{{""enum"":[{Lista(Catalogo.Controles)}]}},
            ""min"":{{""type"":""number""}},""max"":{{""type"":""number""}},""giro"":{{""type"":""number""}},""recorrido"":{{""type"":""number""}},""resistencia"":{{""type"":""number""}}";
        JObject H(string n, string d, JObject e) => new JObject { ["name"] = n, ["description"] = d, ["input_schema"] = e };
        return new JArray
        {
            H("construir", "Añade piezas y conexiones al taller; nunca quita lo que ya hay. Usa nuevo=true para un invento independiente: si el sitio está ocupado se coloca al lado y el resultado dice cuánto se movió. Sin nuevo, las piezas van justo donde digas y las conexiones pueden usar piezas ya existentes. Para rehacer un intento tuyo, borra antes solo sus ids.",
              Esq($@"{{""nombre"":{{""type"":""string""}},""nuevo"":{{""type"":""boolean""}},
                ""piezas"":{{""type"":""array"",""items"":{{""type"":""object"",""properties"":{{{pieza}}},""required"":[""id"",""tipo"",""pos"",""tam""]}}}},
                ""conexiones"":{{""type"":""array"",""items"":{{""type"":""object"",""properties"":{{{con}}},""required"":[""a"",""b"",""tipo""]}}}}}}", "piezas")),
            H("modificar", "Cambia propiedades de piezas existentes. Envía el id y solo los campos que cambian.",
              Esq($@"{{""piezas"":{{""type"":""array"",""items"":{{""type"":""object"",""properties"":{{{pieza}}},""required"":[""id""]}}}}}}", "piezas")),
            H("borrar", "Borra piezas por id, junto con sus conexiones.", Esq(@"{""ids"":{""type"":""array"",""items"":{""type"":""string""}}}", "ids")),
            H("control", "Controla el laboratorio: simular, detener, limpiar (vacía todo el taller: solo si la persona lo pide), deshacer, gravedad (valor en m/s², p. ej. \"1.62\"), guardar o cargar (valor = nombre; cargar lo añade al lado de lo que haya), vuelo (valor = normal o vertical: modo de los aviones).",
              Esq(@"{""orden"":{""enum"":[""simular"",""detener"",""limpiar"",""deshacer"",""gravedad"",""guardar"",""cargar"",""vuelo""]},""valor"":{""type"":""string""}}", "orden")),
            H("probar", "Simula unos segundos pulsando teclas de forma virtual y devuelve mediciones: desplazamiento, altura, velocidad, inclinación y uniones rotas. Después vuelve al diseño.",
              Esq(@"{""segundos"":{""type"":""number""},""teclas"":{""type"":""array"",""items"":{""enum"":[""adelante"",""atras"",""izquierda"",""derecha"",""espacio"",""bajar""]}}}", "segundos")),
        };
    }

    /// Ejecuta una herramienta; "fin" recibe el texto de resultado y si fue error.
    public static IEnumerator Ejecutar(string nombre, JObject x, Action<string, bool> fin)
    {
        if (nombre == "probar") { yield return Probar(x, fin); yield break; }
        string r; bool error = false;
        try { r = Inmediata(nombre, x); }
        catch (Exception e) { r = "Error: " + e.Message; error = true; }
        fin(r, error);
    }

    static string Inmediata(string nombre, JObject x)
    {
        var t = Taller.I;
        var avisos = new List<string>();
        switch (nombre)
        {
            case "construir":
            {
                var inv = new InventoDatos();
                // Se combina con los valores por defecto del tipo, para que un propulsor sin potencia no salga a 0.
                foreach (var p in (x["piezas"] as JArray ?? new JArray()).OfType<JObject>()) inv.piezas.Add(Completar(p, Catalogo.Nueva((string)p["tipo"] ?? "cubo")));
                foreach (var c in (x["conexiones"] as JArray ?? new JArray()).OfType<JObject>()) inv.conexiones.Add(c.ToObject<ConexionDatos>());
                t.Detener();
                t.Recordar();
                if (t.piezas.Count == 0 && !string.IsNullOrEmpty((string)x["nombre"])) t.nombre = (string)x["nombre"];
                List<string> ids; var mover = Vector3.zero;
                // "reemplazar" es el nombre antiguo; ya no quita nada.
                if ((bool?)x["nuevo"] == true || (bool?)x["reemplazar"] == true) { mover = t.AgregarAlLado(inv, avisos); ids = t.Recientes; }
                else ids = t.Agregar(inv, Vector3.zero, avisos);
                Constructor.I?.Encuadrar(ids);
                return $"{ids.Count} piezas añadidas. Total: {t.piezas.Count} piezas y {t.conexiones.Count} conexiones." + (mover.x != 0 ? $" Había cosas en ese sitio: todo se colocó {mover.x} m más a la derecha (+X)." : "") + Avisos(avisos);
            }
            case "modificar":
            {
                t.Detener(); t.Recordar();
                int n = 0;
                foreach (var p in (x["piezas"] as JArray ?? new JArray()).OfType<JObject>())
                {
                    string id = (string)p["id"];
                    if (id == null || !t.piezas.TryGetValue(id, out var pieza)) { avisos.Add($"No existe '{id}'."); continue; }
                    var d = Completar(p, pieza.d);
                    if (!Taller.Validar(d, avisos)) continue;
                    pieza.d = d; pieza.Rehacer(); n++;
                }
                return $"{n} piezas modificadas." + Avisos(avisos);
            }
            case "borrar":
            {
                t.Detener(); t.Recordar();
                int antes = t.piezas.Count;
                foreach (var id in x["ids"] ?? new JArray()) t.Borrar((string)id);
                return $"{antes - t.piezas.Count} piezas borradas.";
            }
            case "control":
            {
                string v = (string)x["valor"] ?? "";
                switch ((string)x["orden"])
                {
                    case "simular": if (t.piezas.Count == 0) throw new Exception("el taller está vacío"); t.Simular(); return "Simulación en marcha.";
                    case "detener": t.Detener(); return "Simulación detenida; las piezas vuelven al diseño.";
                    case "limpiar": t.Limpiar(); return "Taller vacío.";
                    case "deshacer": return t.Deshacer() ? "Deshecho." : "No hay nada que deshacer.";
                    case "gravedad":
                        if (!float.TryParse(v.Replace(',', '.'), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var g) || Mathf.Abs(g) > 1000)
                            throw new Exception("gravedad no válida: " + v);
                        Gravedad(Mathf.Abs(g)); return $"Gravedad: {Mathf.Abs(g)} m/s².";
                    case "vuelo":
                        if (v != "normal" && v != "vertical") throw new Exception("valor debe ser normal o vertical");
                        Avion.Vertical = v == "vertical"; return "Modo de vuelo: " + v + ".";
                    case "guardar": t.Guardar(v.Length > 0 ? v : t.nombre); return $"Guardado como '{t.nombre}'.";
                    case "cargar":
                        if (!t.Cargar(v)) throw new Exception($"no encuentro '{v}'. Guardados: {string.Join(", ", Taller.Guardados())}");
                        Constructor.I?.Encuadrar(t.Recientes); return $"'{v}' cargado.";
                    default: throw new Exception("orden desconocida");
                }
            }
            default: throw new Exception("herramienta desconocida: " + nombre);
        }
    }

    public static void Gravedad(float g)
    {
        Physics.gravity = Vector3.down * g;
        foreach (var rb in UnityEngine.Object.FindObjectsByType<Rigidbody>()) if (!rb.isKinematic) rb.WakeUp();
    }

    static PiezaDatos Completar(JObject cambios, PiezaDatos sobre)
    {
        var o = JObject.FromObject(sobre);
        o.Merge(cambios, new JsonMergeSettings { MergeArrayHandling = MergeArrayHandling.Replace, MergeNullValueHandling = MergeNullValueHandling.Ignore });
        return o.ToObject<PiezaDatos>();
    }

    static string Avisos(List<string> a) => a.Count == 0 ? "" : "\nAvisos:\n- " + string.Join("\n- ", a.Take(25));

    public static IEnumerator Probar(JObject x, Action<string, bool> fin)
    {
        var t = Taller.I;
        if (t.piezas.Count == 0) { fin("El taller está vacío.", true); yield break; }
        float seg = Mathf.Clamp((float?)x["segundos"] ?? 3, .5f, 15);
        t.Detener(); t.Simular();
        Entrada.Simuladas.Clear();
        foreach (var k in x["teclas"] ?? new JArray()) Entrada.Simuladas.Add((string)k);
        var ini = t.piezas.ToDictionary(p => p.Key, p => p.Value.transform.position);
        var altura = ini.ToDictionary(p => p.Key, p => p.Value.y);
        while (t.Simulando && t.TiempoSim < seg)
        {
            foreach (var p in t.piezas) if (altura.TryGetValue(p.Key, out var h)) altura[p.Key] = Mathf.Max(h, p.Value.transform.position.y);
            yield return new WaitForFixedUpdate();
        }
        Entrada.Simuladas.Clear();
        if (!t.Simulando) { fin("La persona detuvo la prueba antes de terminar.", true); yield break; }
        var filas = new JArray();
        // Un renglón por cuerpo rígido basta: las piezas fijas entre sí se mueven juntas.
        foreach (var p in t.piezas.Values.Where(p => !p.cuerpo.isKinematic).GroupBy(p => p.cuerpo).Select(g => g.First()).Take(40))
            filas.Add(new JObject
            {
                ["pieza"] = p.d.id, ["desplazamiento"] = JArray.FromObject((p.transform.position - ini[p.d.id]).A()),
                ["y_max"] = Mathf.Round(altura[p.d.id] * 100) / 100, ["velocidad"] = Mathf.Round(p.cuerpo.linearVelocity.magnitude * 100) / 100,
                ["inclinacion_grados"] = Mathf.Round(Quaternion.Angle(Quaternion.Euler(p.d.rot.V()), p.transform.rotation)), ["masa"] = Mathf.Round(p.cuerpo.mass * 10) / 10,
            });
        string r = new JObject { ["segundos"] = seg, ["uniones_rotas"] = t.Rotas, ["gravedad"] = -Physics.gravity.y, ["cuerpos"] = filas }.ToString(Formatting.None);
        t.Detener();
        fin(r, false);
    }
}
