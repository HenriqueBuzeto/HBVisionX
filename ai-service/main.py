"""Vercel ASGI entry point; keep legacy internal imports resolvable."""
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent / "app"))
from app.main import app
