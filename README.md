# AJ Chromebook Flash Tool — Professional Service Edition preview
One consolidated development branch, version 1.0.0-preview.1. Not a validated service release.

Native Windows Forms .NET 8 application. Build using Build-Windows.ps1 or GitHub Actions. The EXE is self-contained but requires a separately obtained trusted Windows flashrom executable supporting ch341a_spi and a matching USB driver. No third-party binaries redistributed. Driver guide links to the reference repository; no automated installation. USB detection queries Windows PnP. SPI probe displays backend output; operator must select exact chip.

Features: double read and SHA256 backup, fresh read before destructive operations, full-image size check for write, erase, write and verify, logs, searchable starter reference list, firmware source links, BIN comparison, hex preview and byte editing in a separate copy, signature scan for FMAP/CBFS/Intel descriptor. Signature scan is not full structural validation. Firmware downloads and board validation are manual. No verified board-to-chip mappings yet; never infer voltage from board name.

Safety: disconnect AC and battery, verify actual programmer logic voltage and chip voltage, use correct adapter and pin orientation. Some CH341A boards have unsafe 5V logic. Test on spare chip first. Use exact board full firmware preserving device-specific regions. No automatic preservation or recovery guarantee. Keep original backups offline. Do not disable driver signing.

Sources: https://coolstar.org/chromebook/windows.html ; https://github.com/vladikoms/CH341A ; https://flashrom.org/ ; https://mrchromebox.tech/ ; https://github.com/coreboot/coreboot

## Validation gates
- Build Windows executable and inspect CI.
- Test USB driver and JEDEC probe with actual programmer.
- Verify double read, erase, write and readback on spare chips at correct voltages.
- Collect physical chip markings and board revision evidence before adding compatibility mappings.
- Test stock and UEFI recovery on authorized Intel and AMD test devices.
- Only then promote preview to stable v1.0.

## Recovery preview 2
Adds read-only WP status and same-device VPD/HWID preparation with readback verification using separately supplied Windows cbfstool and gbb_utility. Original files are not modified. UEFI download remains an official source link. AP backups restricted to 8/16/32 MiB and W25X40 destructive operations blocked. No physical validation yet.
