using FoundryIqLab;

Console.OutputEncoding = System.Text.Encoding.UTF8;

const string usage = """
    dotnet run -- setup                  check .env and sign-in; creates nothing
    dotnet run -- lab1 ["question"]      index -> knowledge source -> knowledge base -> answer
    dotnet run -- lab2 effort            compare minimal / low / medium reasoning effort
    dotnet run -- lab2                   publish over MCP, let an agent call it
    dotnet run -- lab3 create            create the Foundry agent (or a new version of it)
    dotnet run -- lab3 ask ["question"]  call the agent and read what it did
    dotnet run -- cleanup                delete everything the labs created
    """;

switch (args)
{
    case ["setup"]: await SetupCheck.RunAsync(); break;
    case ["lab1"]: await Lab1.RunAsync(Lab1.DefaultQuestion); break;
    case ["lab1", var question]: await Lab1.RunAsync(question); break;
    case ["lab2"]: await Lab2.RunAsync(); break;
    case ["lab2", "effort"]: await Lab2.CompareEffortAsync(); break;
    case ["lab3", "create"]: await Lab3.CreateAsync(); break;
    case ["lab3", "ask"]: await Lab3.AskAsync(Lab3.DefaultQuestion); break;
    case ["lab3", "ask", var question]: await Lab3.AskAsync(question); break;
    case ["cleanup"]: await Cleanup.RunAsync(); break;
    default:
        Console.WriteLine(usage);
        return 1;
}

return 0;
