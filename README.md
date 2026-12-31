# EasyAutoClicker

Welcome to EasyAutoClicker, a simple and efficient auto-clicking tool designed for ease of use and flexibility. This project is built with C# and WinUI 3.

I built this solely because I could't find a simple auto-clicker that met my needs (looping recordings). I hope you find it useful too!

I'm not a professional designer but the UI works.

## Installing

1. Download the zip for your system (most PCs need `x64`) from the [Releases page](https://github.com/bdngeorge/EasyAutoClicker/releases)
2. Unzip it
3. Right-click `Install.ps1` and choose **Run with PowerShell**. You'll be asked to trust the signing certificate

## Clicker Tab

Here you will find all of the normal auto-clicking features, such as:

- Click Settings
	- Choose a single click, a double click, or holding the button down
	- Choose between mouse buttons
	- Click at the cursor, or at a set position (coordinates)
- Timing (not used when holding)
	- Set or randomize the interval in milliseconds
	- Click until stopped, or a set number of times
- One Start/Stop button, with F9 as the hotkey

The app never presses the mouse on its own window. Move the cursor away to begin.

## Record Tab

Here you can record and playback mouse clicks and keyboard presses, with the following features:

- Input type selections
- Record button (F9)
	- Starts recording mouse and keyboard inputs
	- Stopping prompts you to save the recording as a JSON file
- Play button (F10)
	- Plays back the latest or loaded recording
- Playback Settings
	- Adjust the speed of playback
	- Adjust how many times to repeat the playback
	- Add some randomization to the playback speed (+ 0-Xms)
	- Load file button
		- Prompts to select a JSON file to load