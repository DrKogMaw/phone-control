# Phone Control

Download [Phone Control 1.0.1 for Windows x64](https://github.com/DrKogMaw/phone-control/raw/refs/heads/main/downloads/Phone-Control-1.0.1-x64.msi). The installer’s SHA-256 is `562889152191d0811bce1d49bc2caafb3ddcb17b6fddbb101688dc9a5aeb3715`.

Double-click **Phone Control Setup.msi** on a 64-bit Windows PC, then open **Phone Control** from Start. The installer includes the graphical controller and Android tools. Windows Settings → Apps → Installed apps lets you uninstall it. The portable GUI is **Phone Control.exe** with the adjacent **tools** folder. The PC and Android 11 or newer phone must be on the same local network and able to reach one another. A wired PC can use the same LAN as a Wi-Fi phone.

## Pair once

1. On the phone, enable **Developer options**. On many phones, open **Settings → About phone** and tap **Build number** seven times. Some manufacturers put Build number under **Software information**.
2. In **Developer options**, enable **Wireless debugging** and approve the network if prompted. Tap **Pair device with pairing code** and keep that dialog open.
3. In the PC app’s **Pair phone** tab, enter the complete address from the dialog (for example, `192.168.1.24:37123`) and the six-digit code. Click **Pair phone**.

## Control the phone

1. On the phone, return to the main **Wireless debugging** screen. Its **IP address & port** uses a different port from the one in the pairing dialog.
2. Enter this address in **Control phone** and click **Open phone screen**. If the app finds one connected wireless address, it fills it in for you. A matching open mirror can be reused. In the mirror window, click to tap, drag to swipe, and type with your keyboard. Right-click goes back and middle-click goes home. Copy text on the phone while connected, then press **Ctrl+V** in a Windows app to paste it.
3. Close the mirror or click **End session** to disconnect the app’s connection to that address. For another session, open **Control phone** and enter the phone’s current connection address.

Android remembers the PC after pairing. To revoke access, open **Wireless debugging → Paired devices**, select the PC, and tap **Forget**. You can also turn wireless debugging off between sessions.

## Reduce display delay

Close the phone window and choose **L** in the console launcher, or select **Low-delay video** before opening the screen in the graphical launcher. Use the current connection address from Wireless debugging. This mode targets 1.5 Mbps, limits the long edge to 960 pixels, and allows up to 60 fps. It asks the phone encoder for one frame of latency on devices that support the hint. Small text may look softer. If the phone reacts promptly while the PC picture falls behind, try the phone on 5 GHz Wi-Fi near the access point and keep the PC wired. Use **C** for the original picture quality.

## If the connection fails

- **Pairing failed** — reopen the pairing dialog and copy its new address and code.
- **Paired but unable to connect** — check the address on the main Wireless debugging screen again. Ports can change when Wireless debugging restarts. Guest Wi-Fi or client isolation can prevent devices on the same Wi-Fi network from reaching one another.
- **Screen appears but input fails** — some Xiaomi phones require **USB debugging (Security settings)** under Developer options and a reboot before Android accepts remote input.

## Source and dependencies

The Windows Forms controller is in `PhoneControl.cs`. Run `.\build.ps1` from PowerShell to rebuild the executable using the Windows .NET Framework compiler. Run `.\package.ps1 -WixBin 'C:\path\to\wix3\bin'` with the WiX 3.14.1 tools to rebuild the MSI. Physical input and video travel through the bundled official Windows x64 scrcpy 5.0.1 release and Android Debug Bridge. The pairing code is passed through standard input and cleared from the form after each attempt.

For a source checkout, download the official `scrcpy-win64-v5.0.1.zip` and extract it under `tools` so that `tools/scrcpy-win64-v5.0.1/adb.exe` exists. The installer already includes these tools and their distributed license. The release archive’s verified SHA-256 is `b12a2c4ee8be317422451fc7dcf8ee20a71b5ea7ef9ad73ddd825a25316227a5`. [scrcpy release](https://github.com/Genymobile/scrcpy/releases/tag/v5.0.1) · [Android wireless debugging](https://developer.android.com/tools/adb#connect-to-a-device-over-wi-fi)
