extends SceneTree

# Use the same engine build for the player and the bundled attributions.
func _initialize() -> void:
	var folder := OS.get_cmdline_user_args()[0]
	var main := FileAccess.open(folder.path_join("Godot.txt"), FileAccess.WRITE)
	var credits := FileAccess.open(folder.path_join("Godot-ThirdParty.txt"), FileAccess.WRITE)
	if main == null or credits == null:
		quit(1)
		return
	main.store_line(Engine.get_license_text())
	for component in Engine.get_copyright_info():
		credits.store_line("\n" + component.name)
		for part in component.parts:
			credits.store_line("Files: " + ", ".join(part.files))
			for owner in part.copyright:
				credits.store_line("Copyright " + owner)
			credits.store_line("License: " + part.license)
	for license_name in Engine.get_license_info():
		credits.store_line("\n\n" + license_name + "\n")
		credits.store_line(Engine.get_license_info()[license_name])
	main.close()
	credits.close()
	quit()
