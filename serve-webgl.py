#!/usr/bin/env python3
"""Serve a Unity WebGL build from its extracted directory."""

import argparse
import http.server
import mimetypes
from pathlib import Path


class WebGLHandler(http.server.SimpleHTTPRequestHandler):
    def guess_type(self, path):
        plain = path[:-3] if path.endswith(".gz") else path
        return mimetypes.guess_type(plain)[0] or "application/octet-stream"

    def end_headers(self):
        if self.path.split("?", 1)[0].endswith(".gz"):
            self.send_header("Content-Encoding", "gzip")
        self.send_header("Cache-Control", "no-store")
        super().end_headers()


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("directory", type=Path, help="directory containing index.html")
    parser.add_argument("--port", type=int, default=8000)
    args = parser.parse_args()
    if not (args.directory / "index.html").is_file():
        parser.error("index.html not found in the supplied directory")
    handler = lambda *a, **kw: WebGLHandler(*a, directory=str(args.directory), **kw)
    with http.server.ThreadingHTTPServer(("127.0.0.1", args.port), handler) as server:
        print(f"http://127.0.0.1:{args.port}/", flush=True)
        server.serve_forever()
