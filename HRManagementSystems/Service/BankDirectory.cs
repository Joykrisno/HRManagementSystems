using System.Text.Json;

namespace HRManagementSystems.Service;

// CC0, https://github.com/MdHRShohel/bd-bank-routing, payable institutions, 2026-09-06.
public class BankDirectory(IWebHostEnvironment environment)
{
    public record Branch(string Name, string District, string Routing);
    public record Bank(string Name, Branch[] Branches);
    public Bank[] Banks { get; } = JsonSerializer.Deserialize<Bank[]>(
        File.ReadAllText(Path.Combine(environment.WebRootPath, "data", "banks.json")),
        new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
}
