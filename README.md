# JarvisLab
Si, use claude pero antes de que alguien llegue, no, la use para apoyarme en especial en eso de conectar la api y subirlo a github(soy tonto y no sabia como) pero de ahi nada.

Laboratorio virtual para construir y probar inventos con física, con un asistente que los diseña contigo.

- **Jugar (Windows):** descarga `JarvisLab-Windows.zip` de [Releases](https://github.com/Moninvv/JarvisLab/releases/latest), descomprímelo y abre `JarvisLab.exe`. Si has compilado tú el juego, está en `Build`.
- **Editar:** abre esta carpeta con Unity 6000.4.10f1 y la escena `Assets/Escenas/Laboratorio.unity`.
  Conviene una ruta corta (por ejemplo `D:\Proyectos\JarvisLab`): Unity falla con rutas muy largas.
- **Idioma:** español o inglés, en *Ajustes*.
- **Compilar de nuevo:** menú *Jarvis > Compilar ejecutable para Windows*.

## Jarvis

- **Modo básico (gratis, sin conexión):** ejemplos y órdenes sencillas, en español o en inglés; escribe `ayuda`.
- **Modo completo:** en *Ajustes* pega una clave de API de Claude, o define `ANTHROPIC_API_KEY`. Entiende cualquier
  idea, la construye, la prueba, mide y corrige. Cada petición gasta saldo de la cuenta de la API y envía a Anthropic
  tu mensaje y el estado del taller.
  En *Ajustes* se elige el modelo: Sonnet 5.6 (por defecto, la mitad de precio) u Opus 5.6 (más capaz).
- **Voz:** viene apagada; se enciende en Ajustes y el juego lo recuerda. Usa una voz masculina en español de Windows (Raúl, si está instalada) con efecto de asistente; el tono se ajusta en `Voz.cs`. Con el juego en inglés usa una voz inglesa de Windows, masculina si la hay. Para dictar (V), activa el reconocimiento de voz en línea de Windows.

- **Cerrarlo:** botón *Cerrar* de su panel. Vuelve con el botón *Jarvis* o con Enter.

## Piezas y ejemplos

Hay 51 piezas y 40 ejemplos, por grupos y con foto. Las fotos las hace el propio juego (`Fotos.cs`), así que una pieza o un ejemplo
nuevo tiene la suya sin hacer nada.

## Conducción

Los inventos con ruedas que dirigen usan conducción arcade (ágil, con ayudas). En *Ajustes* se cambia a realista.
El tacto se afina con las constantes de `Vehiculo.cs`.

## Código (`Assets/Scripts`)

| Archivo | Contenido |
|---|---|
| `Modelo.cs` | Formato de los inventos, materiales, tipos y controles |
| `Pieza.cs` | Aspecto y comportamiento de cada pieza |
| `Formas.cs` | Piezas de varias partes. Para añadir una: aquí, en `Catalogo.Grupos` y `Catalogo.Nueva`, su nombre en `Idioma.cs` y su descripción en `Instrucciones` (`Jarvis.cs`) |
| `Idioma.cs` | Textos y nombres en español e inglés. Los archivos guardados usan siempre los nombres internos |
| `Fotos.cs` | Fotos de piezas, uniones, ejemplos e inventos |
| `Taller.cs` | Construir, simular, uniones, guardar |
| `Acciones.cs` | Herramientas que usa Jarvis |
| `Jarvis.cs` | Conversación con Claude, órdenes locales y bandeja |
| `CamaraFija.cs` | Cámara que viaja con el invento y se puede girar, alejar y mover |
| `Gizmo.cs` | Flechas, aros y tiradores de colores para mover, girar y cambiar el tamaño |
| `Avion.cs` | Vuelo fácil para inventos con alas y propulsor |
| `Vehiculo.cs` | Conducción arcade |
| `Constructor.cs`, `Interfaz.cs`, `Voz.cs` | Ratón y cámara, paneles, voz |
| `Plantillas.cs`, `PlantillasVehiculos.cs`, `PlantillasMaquinas.cs` | Inventos de ejemplo |
| `Prueba.cs`, `PruebaMas.cs` | Autoprueba |

Los inventos se guardan en `%USERPROFILE%\AppData\LocalLow\JarvisLab\JarvisLab\inventos`.
