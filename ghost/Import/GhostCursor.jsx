#target photoshop
// File > Scripts > Browse. Import a flat list into a new unsaved document.
(function () {
  var list = File.openDialog("GhostCursor · Bildliste auswählen", "*.txt");
  if (!list) return;
  list.encoding = "UTF-8";
  if (list.length > 100000 || !list.open("r")) throw Error("Liste prüfen");
  var lines;
  try { lines = list.read().replace(/^\uFEFF/, "").replace(/[\r\n]+$/, "").split(/\r?\n/); }
  finally { list.close(); }
  if (!lines.length || lines.length > 40) throw Error("1 bis 40 Bilder auswählen");
  var paths = [], i;
  for (i = 0; i < lines.length; i++) {
    if (!/^[a-z]:\\[^:]+\.(png|jpe?g|tiff?)$/i.test(lines[i]) || /\\\.\.\\/.test(lines[i]))
      throw Error("Die Liste darf nur lokale Bildpfade enthalten.");
    var file = new File(lines[i]);
    if (!file.exists) throw Error("Bild fehlt · " + file.name);
    paths.push(file);
  }
  if (!confirm(paths.length + " Bilder als Ebenen in ein neues Dokument einfügen?")) return;
  var target = null;
  for (i = 0; i < paths.length; i++) {
    var previous = [];
    for (var j = 0; j < app.documents.length; j++) previous.push(app.documents[j].id);
    var source = app.open(paths[i]);
    var opened = true;
    for (j = 0; j < previous.length; j++) if (source.id === previous[j]) opened = false;
    if (!opened) throw Error("Ein Bild ist schon geöffnet. Das Original bleibt unverändert.");
    try {
      if (!target) {
        target = source.duplicate("GhostCursor · Ebenen", true);
        if (target.activeLayer.isBackgroundLayer) target.activeLayer.isBackgroundLayer = false;
        target.activeLayer.name = paths[i].displayName;
      } else {
        app.activeDocument = source;
        if (source.layers.length > 1) source.flatten();
        var layer = source.activeLayer.duplicate(target, ElementPlacement.PLACEATBEGINNING);
        app.activeDocument = target;
        layer.name = paths[i].displayName;
      }
    } finally { source.close(SaveOptions.DONOTSAVECHANGES); }
  }
  app.activeDocument = target;
})();
