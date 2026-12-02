using Lab5.Characters;
using Lab5.Characters.Interfaces;
using Lab5.Characters.Persistence;
using Moq;
using Xunit;
namespace Lab5.Tests;
public class DataPersistenceTests { [Fact] public async Task PortraitCache_BuffersLocally() { string dir = Path.Combine(Path.GetTempPath(), "Cache_" + Guid.NewGuid()); var dl = new Mock<IBinaryDownloader>(); dl.Setup(d => d.DownloadBytesAsync(It.IsAny<string>())).ReturnsAsync(new byte[] { 1, 2, 3 }); try { var cache = new CharacterPortraitCache(dl.Object, dir); var r1 = await cache.GetOrDownloadAsync("diluc", "http://test/a.png"); Assert.False(r1.FromCache); var r2 = await cache.GetOrDownloadAsync("diluc", "http://test/a.png"); Assert.True(r2.FromCache); dl.Verify(d => d.DownloadBytesAsync(It.IsAny<string>()), Times.Once); } finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); } } [Fact] public void LastSaveStorage_RestoresLastSave() { string dir = Path.Combine(Path.GetTempPath(), "Save_" + Guid.NewGuid()); try { var st = new LastSaveStorage(dir); var disp = new Mock<IDisplayer>(); var g1 = new Game(disp.Object); g1.CreateCharacter("Zhongli", 150, 12, 22); st.SaveSnapshot(g1.ExportState(), "s1.json"); Assert.True(st.HasLastSave()); var g2 = new Game(disp.Object); g2.ImportState(st.LoadLastSave()!); Assert.NotNull(g2.FindCharacter("Zhongli")); } finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); } } }
