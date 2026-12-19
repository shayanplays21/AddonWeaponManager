import os
import sys
import subprocess
from pathlib import Path
from PySide6.QtCore import QThread, Signal
from PySide6.QtWidgets import (QApplication, QWidget, QVBoxLayout, QHBoxLayout, QLabel,
    QLineEdit, QPushButton, QFileDialog, QComboBox, QTextEdit, QMessageBox)

ROOT = Path(getattr(sys, "_MEIPASS", Path(__file__).resolve().parents[1]))
SUPPORTED = {".fbx", ".obj", ".glb", ".gltf", ".blend", ".dae", ".stl", ".ply"}

class Worker(QThread):
    log = Signal(str)
    done = Signal(bool, str)
    def __init__(self, blender, model, output, donor, scale):
        super().__init__()
        self.blender, self.model, self.output = blender, model, output
        self.donor, self.scale = donor, scale
    def run(self):
        try:
            script = ROOT / "blender" / "convert.py"
            cmd = [self.blender, "--background", "--factory-startup", "--python", str(script), "--",
                   self.model, self.output, self.donor, str(self.scale)]
            self.log.emit("Starting Blender background conversion…")
            proc = subprocess.Popen(cmd, stdout=subprocess.PIPE, stderr=subprocess.STDOUT,
                                    text=True, encoding="utf-8", errors="replace")
            for line in proc.stdout:
                line = line.rstrip()
                if line:
                    self.log.emit(line)
            code = proc.wait()
            if code:
                raise RuntimeError(f"Blender exited with code {code}. Check the log above.")
            out = Path(self.output)
            ydr = list(out.glob("*.ydr"))
            ytd = list(out.glob("*.ytd"))
            if not ydr:
                raise RuntimeError("No YDR was exported. Follow docs/Manual-Export.md; no placeholder file was created.")
            if not ytd:
                self.log.emit("NOTE: no separate YTD was exported. Textures may be embedded in the YDR; see docs/Textures.md.")
            self.done.emit(True, str(out))
        except Exception as exc:
            self.done.emit(False, str(exc))

class App(QWidget):
    def __init__(self):
        super().__init__()
        self.setWindowTitle("GTA V Weapon Converter — Legacy Replacement")
        self.resize(780, 650)
        self.worker = None
        layout = QVBoxLayout(self)
        title = QLabel("GTA V WEAPON CONVERTER")
        title.setStyleSheet("font-size:22px;font-weight:700")
        layout.addWidget(title)
        layout.addWidget(QLabel("Prepare a custom model for a GTA V Legacy replacement using Blender + Sollumz."))
        self.model = self.file_row(layout, "3D model", "Choose model…", False)
        self.blender = self.file_row(layout, "Blender executable", "Choose blender.exe…", True)
        self.output = self.folder_row(layout, "Output folder")
        row = QHBoxLayout()
        row.addWidget(QLabel("Donor weapon"))
        self.donor = QComboBox()
        self.donor.addItems(["Assault Rifle", "Carbine Rifle", "Special Carbine", "Bullpup Rifle", "Advanced Rifle", "SMG", "Micro SMG", "Combat Pistol", "Pistol", "Heavy Pistol", "Pump Shotgun", "Assault Shotgun", "Sniper Rifle", "Combat MG"])
        row.addWidget(self.donor, 1)
        layout.addLayout(row)
        row = QHBoxLayout()
        row.addWidget(QLabel("Model scale multiplier"))
        self.scale = QLineEdit("1.0")
        self.scale.setMaximumWidth(120)
        row.addWidget(self.scale)
        row.addStretch(1)
        layout.addLayout(row)
        self.log = QTextEdit()
        self.log.setReadOnly(True)
        self.log.setPlaceholderText("Conversion log appears here…")
        layout.addWidget(self.log, 1)
        row = QHBoxLayout()
        self.run_btn = QPushButton("CONVERT & EXPORT")
        self.run_btn.clicked.connect(self.convert)
        row.addWidget(self.run_btn)
        open_btn = QPushButton("Open output folder")
        open_btn.clicked.connect(self.open_output)
        row.addWidget(open_btn)
        layout.addLayout(row)
        note = QLabel("Outputs are genuine exporter files only. A valid drop-in replacement may still need donor-compatible rigging, geometry, materials and weapon metadata.")
        note.setWordWrap(True)
        note.setStyleSheet("color:#b07830")
        layout.addWidget(note)

    def file_row(self, layout, label, placeholder, exe):
        row = QHBoxLayout(); row.addWidget(QLabel(label))
        edit = QLineEdit(); edit.setPlaceholderText(placeholder); row.addWidget(edit, 1)
        button = QPushButton("Browse")
        def choose():
            if exe:
                path, _ = QFileDialog.getOpenFileName(self, "Select Blender", "", "Blender executable (blender.exe)")
            else:
                path, _ = QFileDialog.getOpenFileName(self, "Select 3D model", "", "3D models (*.fbx *.obj *.glb *.gltf *.blend *.dae *.stl *.ply)")
            if path: edit.setText(path)
        button.clicked.connect(choose); row.addWidget(button); layout.addLayout(row)
        return edit

    def folder_row(self, layout, label):
        row = QHBoxLayout(); row.addWidget(QLabel(label))
        edit = QLineEdit(str(Path.home() / "Desktop" / "GTA Weapon Export")); row.addWidget(edit, 1)
        button = QPushButton("Browse")
        button.clicked.connect(lambda: edit.setText(QFileDialog.getExistingDirectory(self, "Output folder") or edit.text()))
        row.addWidget(button); layout.addLayout(row)
        return edit

    def convert(self):
        model, blender, output = self.model.text().strip(), self.blender.text().strip(), self.output.text().strip()
        if not Path(model).is_file() or Path(model).suffix.lower() not in SUPPORTED:
            QMessageBox.warning(self, "Model missing", "Choose a supported 3D model file."); return
        if not Path(blender).is_file():
            QMessageBox.warning(self, "Blender missing", "Choose blender.exe (Blender 4.0 or newer)."); return
        try:
            scale = float(self.scale.text()); assert scale > 0
        except Exception:
            QMessageBox.warning(self, "Invalid scale", "Enter a positive number, for example 1.0."); return
        Path(output).mkdir(parents=True, exist_ok=True)
        self.run_btn.setEnabled(False); self.log.clear()
        self.worker = Worker(blender, model, output, self.donor.currentText(), scale)
        self.worker.log.connect(self.log.append); self.worker.done.connect(self.finished)
        self.worker.start()

    def finished(self, ok, message):
        self.run_btn.setEnabled(True)
        if ok: QMessageBox.information(self, "Export finished", f"Export files are in:\n{message}")
        else: QMessageBox.critical(self, "Export failed", message)

    def open_output(self):
        path = Path(self.output.text()); path.mkdir(parents=True, exist_ok=True)
        if sys.platform == "win32": os.startfile(str(path))
        elif sys.platform == "darwin": subprocess.Popen(["open", str(path)])
        else: subprocess.Popen(["xdg-open", str(path)])

if __name__ == "__main__":
    app = QApplication(sys.argv)
    window = App(); window.show()
    sys.exit(app.exec())
