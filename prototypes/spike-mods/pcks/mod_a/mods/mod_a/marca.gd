# SPIKE — NO PARA PRODUCCIÓN / SP-10 / 2026-12-03 — code inside a resource pack, outside ModApi.
extends Node

func _ready() -> void:
	get_tree().root.set_meta("marca_gdscript", "mod_a")
