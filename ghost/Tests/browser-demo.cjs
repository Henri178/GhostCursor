// Loopback-only sample. It has no client script, submit endpoint or disk writes.
const http = require("node:http");
const { once } = require("node:events");
const html = `<!doctype html>
<html lang="de"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1">
<title>Testpark · Jahresvergleich</title>
<style>
body{background:#f5f8f6;color:#153a38;font:17px/1.5 system-ui,sans-serif;margin:0}
main{width:min(740px,90%);margin:8vh auto}
h1{letter-spacing:-.03em}
label,#brief-title,#report-title{display:block;font-weight:600;margin:22px 0 8px}
textarea,#brief,#report{display:block;box-sizing:border-box;width:100%;margin-top:8px;resize:vertical;font:16px/1.55 system-ui,sans-serif;
border-radius:8px;border:1px solid #879e95;padding:14px;color:#192f31;background:white}
#brief{min-height:96px;white-space:pre-wrap;overflow-wrap:anywhere}
#report p{margin:0;white-space:pre-wrap;overflow-wrap:anywhere}
textarea:focus,#brief:focus,#report:focus{outline:3px solid #237d72;outline-offset:3px}
</style></head>
<body><main>
<h1>Ertrag im Testpark</h1>
<p>Lokale Übung. Wähle den Jahresvergleich, den Projektvermerk oder die Lücke im Teambericht. Öffne GhostCursor und wähle den Bericht. Deine Notiz soll stehen bleiben.</p>
<form action="/submit"><label>Jahresvergleich <textarea name="bericht" id="target" rows="7"></textarea></label>
<label>Eigene Notizen <textarea id="notes" rows="2">Rückfrage</textarea></label>
<span id="brief-title">Projektvermerk</span>
<div role="textbox" aria-multiline="true" aria-labelledby="brief-title" id="brief" contenteditable="plaintext-only"></div>
<span id="report-title">Teambericht</span>
<div role="textbox" aria-multiline="true" aria-labelledby="report-title" id="report" contenteditable="true"><p><strong>Testpark</strong> · Jahresbilanz</p><p><br></p><p><em>Rückfragen am Freitag</em></p></div>
<button hidden>Senden</button></form>
<p>Diese Übung hat keine Speicherfunktion. Beim Schließen gehen deine Änderungen verloren.</p>
</main></body></html>`;
async function example() {
  let submitted = 0;
  const server = http.createServer((request, response) => {
    if (request.method !== "GET" || request.url.startsWith("/submit"))
      submitted++;
    if (
      request.headers.host !== "127.0.0.1:" + server.address().port ||
      request.method !== "GET" ||
      !/^\/(?:\?case=\d+)?$/.test(request.url)
    ) {
      response.writeHead(404);
      response.end();
      return;
    }
    response.writeHead(200, {
      "content-type": "text/html; charset=utf-8",
      "content-security-policy":
        "default-src 'none'; style-src 'unsafe-inline'; form-action 'none'; frame-ancestors 'none'; base-uri 'none'",
      "cache-control": "no-store",
      "referrer-policy": "no-referrer",
    });
    response.end(html);
  });
  server.listen(0, "127.0.0.1");
  await once(server, "listening");
  return {
    server,
    url: "http://127.0.0.1:" + server.address().port + "/",
    submissions: () => submitted,
  };
}
if (require.main === module)
  example().then(({ url, server }) => {
    console.log("Testformular öffnen", url);
    console.log(
      "Mit Strg+C beenden. Nach 15 Minuten endet die Übung automatisch.",
    );
    setTimeout(() => server.close(), 15 * 60 * 1000).unref();
  });
module.exports = { example };
