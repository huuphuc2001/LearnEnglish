using LearnEnglish.Data;

namespace LearnEnglish;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        VocabularyDatabase.EnsureCreated();
        Application.Run(new MainForm());
    }
}