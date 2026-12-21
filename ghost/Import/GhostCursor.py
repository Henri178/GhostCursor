"""Run in Blender's Scripting workspace, then choose the GhostCursor list."""
import os
from pathlib import Path
import bpy
from bpy_extras.io_utils import ImportHelper


def read_list(path):
    if os.path.getsize(path) > 100_000:
        raise ValueError("Liste zu groß")
    images = Path(path).read_text(encoding="utf-8-sig").splitlines()
    if not 1 <= len(images) <= 40:
        raise ValueError("Erwartet werden 1 bis 40 Bilder")
    for item in images:
        p = Path(item)
        if (not p.is_absolute() or len(p.drive) != 2 or ":" in item[2:]
                or p.suffix.lower() not in {".jpg", ".jpeg", ".tif", ".tiff", ".png"}
                or ".." in p.parts or not p.is_file()):
            raise ValueError("Lokale Bilddateien prüfen")
    return images


def import_references(context, path):
    images = read_list(path)
    group = bpy.data.collections.new("GhostCursor · Referenzen")
    context.scene.collection.children.link(group)
    try:
        for i, image_path in enumerate(images):
            image = bpy.data.images.load(image_path, check_existing=True)
            ref = bpy.data.objects.new(Path(image_path).stem, None)
            group.objects.link(ref)
            ref.empty_display_type = 'IMAGE'
            ref.data = image
            ref.empty_display_size = 2.8
            ref.location = (3 * (i % 4), -3 * (i // 4), 0)
    except Exception:
        for obj in list(group.objects):
            bpy.data.objects.remove(obj, do_unlink=True)
        bpy.data.collections.remove(group)
        raise
    return group


class GhostCursorImport(bpy.types.Operator, ImportHelper):
    bl_idname = "import_scene.ghost_cursor"
    bl_label = "GhostCursor · Referenzen importieren"
    bl_options = {'REGISTER', 'UNDO'}
    filename_ext = ".txt"
    filter_glob: bpy.props.StringProperty(default="*.txt", options={'HIDDEN'})

    def execute(self, context):
        try:
            import_references(context, self.filepath)
        except Exception as error:
            self.report({'ERROR'}, str(error))
            return {'CANCELLED'}
        return {'FINISHED'}


if __name__ == "__main__":
    old = getattr(bpy.types, "IMPORT_SCENE_OT_ghost_cursor", None)
    if old:
        bpy.utils.unregister_class(old)
    bpy.utils.register_class(GhostCursorImport)
    bpy.ops.import_scene.ghost_cursor('INVOKE_DEFAULT')
