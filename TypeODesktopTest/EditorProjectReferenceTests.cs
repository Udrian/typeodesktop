using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Xml.Linq;

namespace TypeODesktopTest
{
    public class EditorProjectReferenceTests
    {
        [Fact]
        public void DesktopEditor_ExcludesGeneratedTypeDTKReferences()
        {
            var targets = Path.GetFullPath(Path.Combine(TestDirectory(), "..", "TypeDDesktop", "Directory.Build.targets"));
            var project = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.proj");
            try
            {
                new XDocument(
                    new XElement("Project",
                        new XElement("ItemGroup",
                            Reference(@"local\TypeDTK\TypeDTK.csproj", "TypeDTK"),
                            Reference(@"cache\TypeDTK\TypeDTK.csproj", "TypeDTK"),
                            Reference(@"local\TypeOTK\TypeOTK.csproj", "TypeOTK"),
                            Reference(@"local\TypeDCore\TypeDCore.csproj", "TypeDCore")),
                        new XElement("Import", new XAttribute("Project", targets)))).Save(project);

                var start = new ProcessStartInfo("dotnet") { RedirectStandardOutput = true, RedirectStandardError = true };
                start.ArgumentList.Add("msbuild");
                start.ArgumentList.Add(project);
                start.ArgumentList.Add("-getItem:ProjectReference");
                using var process = Process.Start(start);
                var output = process.StandardOutput.ReadToEnd();
                var error = process.StandardError.ReadToEnd();
                process.WaitForExit();
                Assert.True(process.ExitCode == 0, error);
                using var result = JsonDocument.Parse(output);
                var names = result.RootElement.GetProperty("Items").GetProperty("ProjectReference")
                    .EnumerateArray().Select(reference => reference.GetProperty("Name").GetString()).ToArray();
                Assert.Equal(new[] { "TypeOTK", "TypeDCore" }, names);
            }
            finally
            {
                File.Delete(project);
            }
        }

        private static XElement Reference(string path, string name) =>
            new XElement("ProjectReference", new XAttribute("Include", path), new XAttribute("Name", name));

        private static string TestDirectory([CallerFilePath] string file = "") => Path.GetDirectoryName(file);
    }
}
