# DEKU 1.2 — Windows local assistant

An experimental Windows voice and text assistant for opening supported apps, filename search, previewing web searches, timers, notes and reusable multi-step routines. Optional local AI downloads Qwen and llama.cpp separately; no API key is required.

## Build and run
Use 64-bit Windows with .NET Framework 4.x and WPF, run Build.cmd in this folder, then open the resulting DEKU.exe. For details, see README.txt. Use Ctrl+Alt+Space to activate the voice command listener. Review multi-step plans before running them.

## Test
Run DEKU.exe --test and inspect check.log. The offline suite does not launch apps or use the physical microphone. The original local 1.2 build reported 160 checks; this release uses the default Windows icon, not the original unverified artwork. Physical microphone and broader real-world reliability are not claimed.

## Training
Python 3 and NumPy are required only to retrain. In the root, run python train.py to regenerate intent.json. The command classifier was trained on 2,994 synthetic examples; accuracy on a small held-out synthetic set measures recognition, not guaranteed execution. To regenerate the separate synthetic creator-draft model, change to creator-model and run python train_creator.py. No personal chats or saved routines are included.

## Privacy and limitations
The optional local model is text-only and does not execute OS commands. Filename searches run locally and are bounded. Routines persist locally as plain text; avoid sensitive information. Keep the microphone off unless you intend to use voice commands. Review commands and stop if uncertain. AI answers can be incorrect.

## License
The original project components are licensed under GPL-3.0; see LICENSE. Copyright (c) 2026–2027 Raghvendra Singh Pal, for rights held in the project. Third-party components are separately licensed; see THIRD_PARTY_NOTICES.md. No affiliation with OpenAI, Qwen, ggml, Microsoft or any entertainment franchise is claimed.
