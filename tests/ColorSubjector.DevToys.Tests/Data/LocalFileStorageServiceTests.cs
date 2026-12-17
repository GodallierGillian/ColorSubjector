using System.Text;
using ColorSubjector.Data;
using ColorSubjector.Utils.Exceptions;
using DevToys.Api;

namespace ColorSubjector.Tests.Data;

/// <summary>Tests of <see cref="LocalFileStorageService"/>, on a temporary folder deleted after each test.</summary>
public sealed class LocalFileStorageServiceTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "ColorSubjectorTests", Guid.NewGuid().ToString("N"));

    /// <summary>Creates the temporary folder.</summary>
    public LocalFileStorageServiceTests() => Directory.CreateDirectory(_folder);

    /// <summary>Deletes the temporary folder.</summary>
    public void Dispose()
    {
        if (Directory.Exists(_folder))
            Directory.Delete(_folder, recursive: true);
    }

    /// <summary>A written text can be read back identically.</summary>
    [Fact]
    public async Task WriteThenRead_RoundTripsContent()
    {
        var service = new LocalFileStorageService();
        string path = Path.Combine(_folder, "palette.css");
        const string content = ":root {\n  --primary-500: #3b82f6; /* générée */\n}\n";

        await service.WriteAllTextAsync(path, content);

        Assert.True(service.FileExists(path));
        Assert.Equal(content, await service.ReadAllTextAsync(path));
    }

    /// <summary>Files are written in UTF-8 without BOM (expected by CSS / JS / JSON tools).</summary>
    [Fact]
    public async Task Write_UsesUtf8WithoutBom()
    {
        var service = new LocalFileStorageService();
        string path = Path.Combine(_folder, "palette.json");

        await service.WriteAllTextAsync(path, "{ \"é\": 1 }");

        byte[] bytes = await File.ReadAllBytesAsync(path);
        Assert.Equal((byte)'{', bytes[0]);
        Assert.Equal("{ \"é\": 1 }", Encoding.UTF8.GetString(bytes));
    }

    /// <summary>Missing parent folders are created.</summary>
    [Fact]
    public async Task Write_CreatesMissingFolders()
    {
        var service = new LocalFileStorageService();
        string path = Path.Combine(_folder, "a", "b", "theme.scss");

        await service.WriteAllTextAsync(path, "$x: 1;");

        Assert.True(File.Exists(path));
    }

    /// <summary>An existing file is replaced, not appended to.</summary>
    [Fact]
    public async Task Write_ReplacesExistingFile()
    {
        var service = new LocalFileStorageService();
        string path = Path.Combine(_folder, "palette.css");

        await service.WriteAllTextAsync(path, "a much longer first content");
        await service.WriteAllTextAsync(path, "short");

        Assert.Equal("short", await service.ReadAllTextAsync(path));
    }

    /// <summary>Reading a missing file raises the business exception, with the path.</summary>
    [Fact]
    public async Task Read_MissingFile_ThrowsFileStorageException()
    {
        var service = new LocalFileStorageService();
        string path = Path.Combine(_folder, "missing.css");

        FileStorageException ex = await Assert.ThrowsAsync<FileStorageException>(() => service.ReadAllTextAsync(path));

        Assert.Equal(path, ex.Path);
        Assert.IsAssignableFrom<IOException>(ex.InnerException);
    }

    /// <summary>Writing where a folder already exists raises the business exception.</summary>
    [Fact]
    public async Task Write_OnAFolder_ThrowsFileStorageException()
    {
        var service = new LocalFileStorageService();

        await Assert.ThrowsAsync<FileStorageException>(() => service.WriteAllTextAsync(_folder, "x"));
    }

    /// <summary>Invalid arguments are rejected immediately.</summary>
    [Fact]
    public async Task InvalidArguments_AreRejected()
    {
        var service = new LocalFileStorageService();

        await Assert.ThrowsAnyAsync<ArgumentException>(() => service.WriteAllTextAsync(" ", "x"));
        await Assert.ThrowsAsync<ArgumentNullException>(() => service.WriteAllTextAsync(Path.Combine(_folder, "x"), null!));
        Assert.False(service.FileExists(""));
    }

    /// <summary>The save dialog writes the content in the stream returned by DevToys.</summary>
    [Fact]
    public async Task SaveWithPicker_WritesIntoPickedStream()
    {
        string picked = Path.Combine(_folder, "picked.css");
        var storage = new FakeDevToysFileStorage { PickedPath = picked };
        var service = new LocalFileStorageService(storage);

        bool saved = await service.SaveWithPickerAsync("body{}", [".css"]);

        Assert.True(saved);
        Assert.Equal([".css"], storage.LastFileTypes);
        Assert.Equal("body{}", await File.ReadAllTextAsync(picked));
    }

    /// <summary>Canceling the dialog is not an error.</summary>
    [Fact]
    public async Task SaveWithPicker_UserCancels_ReturnsFalse()
    {
        var service = new LocalFileStorageService(new FakeDevToysFileStorage { PickedPath = null });

        Assert.False(await service.SaveWithPickerAsync("body{}", [".css"]));
    }

    /// <summary>Without the DevToys service (CLI), the save dialog is not available.</summary>
    [Fact]
    public async Task SaveWithPicker_WithoutDevToysStorage_Throws()
    {
        var service = new LocalFileStorageService();

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.SaveWithPickerAsync("x", [".css"]));
    }

    /// <summary>Minimal fake of the DevToys file storage: only the save dialog is implemented.</summary>
    private sealed class FakeDevToysFileStorage : IFileStorage
    {
        /// <summary>File "chosen" in the fake save dialog (null = user canceled).</summary>
        public string? PickedPath { get; init; }

        /// <summary>File types requested by the last call to the save dialog.</summary>
        public string[] LastFileTypes { get; private set; } = [];

        public string AppCacheDirectory => Path.GetTempPath();

        public ValueTask<FileStream?> PickSaveFileAsync(params string[] fileTypes)
        {
            LastFileTypes = fileTypes;
            return ValueTask.FromResult(PickedPath is null ? null : new FileStream(PickedPath, FileMode.Create, FileAccess.Write));
        }

        public ValueTask<SandboxedFileReader?> PickOpenFileAsync(params string[] fileTypes) => throw new NotSupportedException();

        public ValueTask<SandboxedFileReader[]> PickOpenFilesAsync(params string[] fileTypes) => throw new NotSupportedException();

        public ValueTask<string?> PickFolderAsync() => throw new NotSupportedException();

        public bool FileExists(string relativeOrAbsoluteFilePath) => throw new NotSupportedException();

        public FileStream OpenReadFile(string relativeOrAbsoluteFilePath) => throw new NotSupportedException();

        public FileStream OpenWriteFile(string relativeOrAbsoluteFilePath, bool replaceIfExist) => throw new NotSupportedException();

        public FileInfo CreateSelfDestroyingTempFile(string? desiredFileExtension = null) => throw new NotSupportedException();
    }
}
