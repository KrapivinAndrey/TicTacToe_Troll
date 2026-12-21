import pathlib
import sys
import unittest


root = pathlib.Path(sys.argv.pop() if len(sys.argv) > 1 else "Builds/WebGL")


class WebGLLayoutTests(unittest.TestCase):
    def test_mobile_viewport_and_full_canvas(self):
        html = (root / "index.html").read_text()
        css = (root / "TemplateData/style.css").read_text()
        self.assertIn('name="viewport"', html)
        self.assertIn('width=device-width', html)
        self.assertIn('height: 100dvh', css)
        self.assertIn('width: 100% !important', css)
        self.assertIn('height: 100% !important', css)
        self.assertIn('transform: none !important', css)


if __name__ == "__main__":
    unittest.main()
