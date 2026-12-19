# زمان‌سنج تاچ کلاس

A lightweight Windows time-and-fee tracker built with .NET 8 Windows Forms.

## Features
- Dark Neon interface with a charcoal background and subtle electric-blue accents.
- Live elapsed-time and fee calculation.
- Persian calendar date and time.
- Start, pause, resume and reset controls.
- Locks the per-minute rate while a session is active.
- Exports a TXT report or a PNG/JPG snapshot.
- Always-on-top pin toggle.
- Multiple independent application windows: each launch runs in its own process with its own timer and session data.

## Run
Open `TouchClass_TimeMoneyCounter.sln` in Visual Studio 2022 or newer with the .NET 8 SDK and Windows Forms workload, then build and run the project.

## Multi-instance behavior
The application intentionally does not use a single-instance mutex, shared timer, or process-wide shutdown mechanism. Launching the executable again starts a separate session window. Closing one window should not close other launched instances.

## Reset behavior
Reset clears the elapsed time, calculated amount, event history, rate lock and per-minute rate (back to zero). The session title is retained for convenience.
