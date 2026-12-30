extends SceneTree
## Loads everything in the exported pack, so a broken shader or a missing import cannot ship. Godot itself exports both without a word.
## Usage: godot --headless --main-pack Sootline.pck -s tools/ci/check_pack.gd -- <number of imported assets>. Compile errors go to the log, which export.sh reads.
var shaders := 0; var assets := 0; var scenes := 0; var bad := 0

func _init() -> void:
	walk("res://")
	var want := int(OS.get_cmdline_user_args()[0])
	if assets != want: fail("%d imported assets in the pack, %d in the project" % [assets, want])
	if shaders == 0 or scenes == 0: fail("no shaders or no scenes in the pack")
	print("pack holds %d shaders, %d imported assets, %d scenes, %d faults" % [shaders, assets, scenes, bad])
	quit(1 if bad else 0)

func fail(s: String) -> void:
	bad += 1; printerr("ERROR " + s)

func walk(dir: String) -> void:
	for d in DirAccess.get_directories_at(dir):
		if not d.begins_with("."): walk(dir.path_join(d))
	for f in DirAccess.get_files_at(dir):
		var p := dir.path_join(f)
		if f.ends_with(".import"):
			assets += 1; p = p.trim_suffix(".import")
			if ResourceLoader.load(p) == null: fail("cannot load " + p)
		elif f.trim_suffix(".remap").ends_with(".gdshader"):
			shaders += 1; var s := ResourceLoader.load(p.trim_suffix(".remap")) as Shader
			if s == null: fail("cannot load " + p); continue
			var m := ShaderMaterial.new(); m.shader = s; s.get_shader_uniform_list()
		elif f.trim_suffix(".remap").ends_with(".tscn"):
			scenes += 1
			if not ResourceLoader.exists(p.trim_suffix(".remap")): fail("no scene " + p)
