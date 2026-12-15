"""
Tiny local web server for the Unity WebGL build.

Usage (from the repo root):   python serve.py   (finds the build folder automatically)
Then open:                    http://localhost:8000

Why not "python -m http.server"?  If Unity built the game with Brotli/Gzip compression
(.br / .gz files), the browser must be told the files are compressed via a
"Content-Encoding" header. The plain server does not send it, so the game never loads.
This script sends the right headers, and works for uncompressed builds too.
"""
import functools
import http.server
import os
import sys

REPO_ROOT = os.path.dirname(os.path.abspath(__file__))


def find_build_folder():
    """Return the folder that holds the WebGL index.html (Build/WebGL, Build/Web, or Build itself)."""
    candidates = [
        os.path.join(REPO_ROOT, "Build", "WebGL"),
        os.path.join(REPO_ROOT, "Build", "Web"),
        os.path.join(REPO_ROOT, "Build"),
    ]
    for folder in candidates:
        if os.path.isfile(os.path.join(folder, "index.html")):
            return folder
    return None


BUILD_FOLDER = find_build_folder()
PORT = int(sys.argv[1]) if len(sys.argv) > 1 else 8000
ENCODINGS = {".br": "br", ".gz": "gzip"}


class UnityWebGLHandler(http.server.SimpleHTTPRequestHandler):
    extensions_map = {
        **http.server.SimpleHTTPRequestHandler.extensions_map,
        ".wasm": "application/wasm",
        ".js": "text/javascript",
        ".data": "application/octet-stream",
    }

    def guess_type(self, path):
        # "Foo.wasm.br" should be reported as wasm, not as an unknown ".br" file.
        for suffix in ENCODINGS:
            if path.endswith(suffix):
                return super().guess_type(path[: -len(suffix)])
        return super().guess_type(path)

    def end_headers(self):
        requested = self.path.split("?")[0]
        for suffix, encoding in ENCODINGS.items():
            if requested.endswith(suffix):
                self.send_header("Content-Encoding", encoding)
        super().end_headers()


if __name__ == "__main__":
    if BUILD_FOLDER is None:
        sys.exit("Could not find index.html in Build/WebGL, Build/Web or Build. Build the game first.")

    handler = functools.partial(UnityWebGLHandler, directory=BUILD_FOLDER)
    with http.server.ThreadingHTTPServer(("", PORT), handler) as server:
        print(f"Serving {BUILD_FOLDER}\nOpen http://localhost:{PORT}  (Ctrl+C to stop)")
        try:
            server.serve_forever()
        except KeyboardInterrupt:
            print("\nStopped.")
