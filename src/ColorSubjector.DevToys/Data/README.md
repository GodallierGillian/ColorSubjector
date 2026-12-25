# Data

Access to files, settings, the network and other external resources.

## Folders

| Folder | Role |
| --- | --- |
| [Interfaces](Interfaces/README.md) | Contracts of the data layer, which let the tests replace the real access. |

## Files

| File | Role |
| --- | --- |
| `LocalFileStorageService.cs` | `IFileStorageService` implementation based on `IO` for paths, and on the DevToys `IFileStorage` service for the save dialog. |
