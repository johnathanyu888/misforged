import { createServer } from "node:http";
import { createServer as tcp } from "node:net";
import { createHash } from "node:crypto";
import { readFileSync } from "node:fs";
import { networkInterfaces } from "node:os";

const WEB = 7790, GAME = 7791, games = new Set(), pages = new Set();
let count = 0, from = "", newest = null;

const page = new URL("./hands.html", import.meta.url);
const web = createServer((q, r) => {
  const host = /^[\w.-]+/.exec(q.headers.host ?? "")?.[0] ?? "localhost", here = host === "localhost" || host === "127.0.0.1";
  r.writeHead(200, { "content-type": "text/html; charset=utf-8", ...(here ? {} : { "content-disposition": 'attachment; filename="misforged-webcam.html"' }) });
  r.end(here ? readFileSync(page) : readFileSync(page, "utf8").replace('location.hostname : ""', `location.hostname : "${host}"`));
});

const good = (line) => line.length < 6000 && /^[-0-9.,;|e]+$/.test(line);
const frame = (text) => { const b = Buffer.from(text); return Buffer.concat([Buffer.from([0x81, b.length]), b]); };

web.on("upgrade", (q, s) => {
  const key = q.headers["sec-websocket-key"];
  if (!key) return s.destroy();
  s.write("HTTP/1.1 101 Switching Protocols\r\nUpgrade: websocket\r\nConnection: Upgrade\r\nSec-WebSocket-Accept: " + createHash("sha1").update(key + "258EAFA5-E914-47DA-95CA-C5AB0DC85B11").digest("base64") + "\r\n\r\n");
  s.setNoDelay(true);
  newest = s;
  pages.add(s);
  from = s.remoteAddress;
  console.log("webcam page connected from", from);
  let rest = Buffer.alloc(0);
  const tell = setInterval(() => s.write(frame(s !== newest ? "old" : games.size ? "game" : "waiting")), 1000);
  s.on("data", (d) => {
    rest = Buffer.concat([rest, d]);
    for (;;) {
      if (rest.length < 6) return;
      let n = rest[1] & 127, at = 2;
      if (n === 126) { if (rest.length < 8) return; n = rest.readUInt16BE(2); at = 4; }
      else if (n === 127) return s.destroy();
      if (rest.length < at + 4 + n) return;
      const op = rest[0] & 15, mask = rest.subarray(at, at + 4), body = Buffer.from(rest.subarray(at + 4, at + 4 + n));
      rest = rest.subarray(at + 4 + n);
      if (op === 8) return s.end();
      if (op !== 1 || s !== newest) continue;
      for (let i = 0; i < n; i++) body[i] ^= mask[i & 3];
      const line = body.toString();
      if (!good(line)) continue;
      count++;
      for (const g of games) if (g.writableLength < 20000) g.write(line + "\n");
    }
  });
  const done = () => { clearInterval(tell); pages.delete(s); if (newest === s) newest = [...pages].pop() ?? null; };
  s.on("close", done);
  s.on("error", done);
});

tcp((s) => {
  s.setNoDelay(true);
  games.add(s);
  console.log("game connected");
  const done = () => games.delete(s);
  s.on("close", done);
  s.on("error", done);
}).listen(GAME, "127.0.0.1");

web.listen(WEB, "0.0.0.0", () => {
  const all = Object.values(networkInterfaces()).flat().filter((a) => a.family === "IPv4" && !a.internal).map((a) => a.address);
  console.log("Open on the laptop to download the page:", all.map((a) => `http://${a}:${WEB}`).join("  or  "));
});
setInterval(() => { if (count) console.log(`${(count / 5).toFixed(0)} updates a second, ${games.size ? "game connected" : "waiting for the game"}`); count = 0; }, 5000);
