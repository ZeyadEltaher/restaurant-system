# UI reference source

The original user-supplied Avalonia reference is preserved byte-for-byte in `MainWindow.axaml.gz` to keep the repository text/binary footprint small.

- Original filename: `MainWindow.axaml`
- Original size: 52,313 bytes
- Original line count: 820
- SHA-256 after decompression: `d9269ffff3e73c7ec3f02e5773440bf176de879d1a202091d4f5fb10e2c646e4`

Restore the unchanged source with:

```sh
gzip -dc docs/ui-reference/MainWindow.axaml.gz > docs/ui-reference/MainWindow.axaml
sha256sum docs/ui-reference/MainWindow.axaml
```

This is a documentation/reference asset only. It is not part of the desktop application's Avalonia resources and must not be compiled as an application view.
