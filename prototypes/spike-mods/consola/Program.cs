// SPIKE — NO PARA PRODUCCIÓN / Pregunta: carga de mods con Godot 4.7.2 mono (SP-10) / Fecha: 2026-12-03
// Usage: SpikeModsConsola <parametros.json> <dir mods> <dir data> <salida.txt>
using SpikeModHost;

var inf = new Informe();
inf.Anotar("contexto", "CON");
Bateria.Ejecutar(Parametros.Leer(args[0]), args[1], args[2], incluirBucle: true, inf);
inf.Guardar(args[3]);
