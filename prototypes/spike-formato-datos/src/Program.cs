// SPIKE — NO PARA PRODUCCIÓN / Pregunta: ¿TOML o JSON con esquema para data/? (SP-5) / Fecha: 2026-11-30
// Uso: dotnet run -c Release -- medir | hash
using SpikeFormatoDatos;

var raiz = AppContext.BaseDirectory;
while (!File.Exists(Path.Combine(raiz, "FormatoDatos.csproj"))) raiz = Path.GetDirectoryName(raiz)!;

Console.OutputEncoding = System.Text.Encoding.UTF8;
var medicion = new Medicion(raiz, Console.Out);
if (args.FirstOrDefault() == "hash") medicion.SoloHash();
else medicion.Todo();
