"""The Colab tool with its own login (the user's second Google account).
The login has its own name in the computer's password store, so the one used by sher-e-shahar is never read or replaced."""
import os, sys
from pathlib import Path
from colab_cli import auth
auth.KEYRING_SERVICE_NAME = "google-colab-cli-sapuwa"
auth.LEGACY_TOKEN_PATH = "/nonexistent/token.json"
from colab_cli.cli import main
sys.argv[1:1] = ["--config", str(Path(__file__).parent / "colab2_state.json")]
sys.exit(main())
