DEKU 1.2   /   Windows desktop assistant
========================================

Extract the ZIP and open DEKU.exe. You can move this standalone app to your
preferred folder. It does not install a startup task. Run one copy at a time.

Voice
-----
Use Ctrl+Alt+Space from any window while DEKU is running. If another program
owns the shortcut, click Mic or press Ctrl+Space in DEKU. Wait for Listening,
then say one English command. Press Esc to stop. "Read aloud" speaks answers.
The microphone is off between requests. Voice check uses synthetic speech.

Try "open calculator", "open downloads", "check battery", "open Instagram
messages in Brave", "open Spotify", "set a timer for five minutes", "show
timers", "what time is it", "draft a payment reminder" or "in Hinglish".
DEKU offers the installed Spotify or WhatsApp app when it finds a match.
The web version is the fallback. It does not play tracks for you.
Choose Commands to see more. Recognition can make mistakes. A matched voice
shortcut may run immediately. Use Dictate text for questions or longer inputs.
Dictation fills the box for review. Press Enter or Run to submit it.

Windows actions
---------------
Show apps lists the eligible Windows apps. "Open Spotify" previews a desktop
launch when the app is installed. Partial names offer a choice. Shortcuts
such as Calculator may run immediately. Use "refresh apps" after installing
new software. Window detection is best effort and can miss delayed launches.

Find my invoice in Downloads
Search Documents for essays
Find DEKU-Guide-12.txt in Documents
Search Google for Java examples
Search YouTube for video editing
Open calculator then check battery
Teach study mode = open notepad then set a timer for 25 minutes
Run study mode
Show routines
Forget study mode

Review each plan before clicking Run. Plans support up to eight steps.
A search opens a results page in the browser after approval. DEKU does
not read the page. A failed step can stop a plan. Prior steps remain in effect.
Named routines persist as plain text in %LOCALAPPDATA%\DEKU\routines.json.
Use harmless names and avoid confidential data. Clear chat keeps routines.
Voice recognizes common phrases and saved routine names. Free-form speech
appears in the text box for review. Voice recognition uses Windows English,
while typed text also supports some Hinglish commands.

Filename search checks common folders such as Documents, Downloads, Desktop,
Pictures, Music and Videos. It skips hidden, system and linked items and
stops at six seconds, 75,000 entries or 100 matches. Up to eight results
are shown. Show in Explorer selects an item without running it.

Type or dictate
---------------
  Explain the difference between RAM and storage in two sentences.
  Calculate 1750 * 4
  Remind me in 20 minutes to check the oven
  Note book the studio on Friday
  Show my notes
  Search YouTube for editing tutorials
  Draft a reply to a brand asking for 2 reels
  Try again

General questions use the separate Local AI download. Choose Local AI once
on a new PC and keep the app open until it finishes. It retrieves a Windows
CPU release of llama.cpp from ggml-org on GitHub and Qwen2.5-1.5B-Instruct
Q4_K_M from Qwen on Hugging Face. Each download is checked against its SHA-256.
Allow about 1.2 GB of internet traffic and extra space for the runtime.
The files live under %LOCALAPPDATA%\DEKU\LocalAI. Reopening DEKU reuses them.
The first question starts a local llama-server process on the loopback interface.
Closing the window stops that process. The small model can make mistakes. It has
no live web access. Its answers are text only and cannot run Windows commands.

Privacy and limits
------------------
Direct Windows actions are limited to supported commands. Websites open in
your browser. Suggested searches only open after you click Open in browser.
No API key is needed. DEKU doesn't send messages or read other apps.
The small offline creator writer works even without the larger model.
Notes and timers are held in memory. Clear chat resets conversation context
but keeps notes and timers. Closing DEKU discards them. Keep Windows awake
for timely reminders. Avoid entering passwords or other sensitive information.

Developers
----------
Build.cmd in the source directory builds from the included source with the x64 .NET Framework
compiler on Windows. Run the rebuilt DEKU.exe with --test in a writable folder
to generate check.log. The command tests don't launch apps or use the mic.
Runtime and model are fetched separately from their official projects.
https://github.com/ggml-org/llama.cpp
https://huggingface.co/Qwen/Qwen2.5-1.5B-Instruct-GGUF
