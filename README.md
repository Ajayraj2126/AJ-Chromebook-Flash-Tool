# AJ Chromebook Flash Tool
v0.2.0 development preview. Native Windows x64 WinForms GUI for external CH341A SPI service. Not hardware validated.
## Build
Run Build.ps1 with .NET 10 SDK or download the Windows artifact from Actions after a successful run.
## Backend
Supply a trusted Windows flashrom.exe supporting ch341a_spi and its required USB driver/DLLs. No third-party binaries are redistributed. References: https://flashrom.org/ and https://github.com/vladikoms/CH341A.
## Safety
Disconnect AC and battery. Verify chip markings, pin 1, supply and logic voltage with appropriate equipment. Use a proper 1.8V adapter where required. Never infer voltage from board name. Test on spare hardware. This preview requires matching double reads and a fresh pre-write read; exact board/image compatibility and preservation of device-specific data remain manual. Do not use on production hardware until validated.
Model reference: https://coolstar.org/chromebook/windows.html. Board-to-chip mappings and automatic driver setup are pending. No standalone erase action: flashrom manages erase during write.

## v0.2
USB PnP enumeration for CH341A parallel-mode IDs and SHA256 BIN comparison. USB enumeration is not proof of electrical safety or driver compatibility.
