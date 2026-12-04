using System.Threading.Tasks;
using Unity.Services.Core;

/// <summary>
/// One shared startup for Unity Services. Everything that needs it — analytics and
/// in-app purchases — awaits this instead of calling UnityServices.InitializeAsync()
/// for itself.
///
/// WHY THIS EXISTS: GameAnalytics and IAPManager each used to call InitializeAsync()
/// on their own, in the same frame at launch. Two overlapping calls leave the Analytics
/// SDK half-built: its AnalyticsContainer GameObject gets created and left ENABLED with
/// no service attached, and its Update() then throws a NullReferenceException on every
/// frame for the rest of the session (thousands of them). Analytics still reports
/// "started", because one of the two races through fine — which is what makes it
/// confusing to track down.
///
/// The first caller starts it; everyone else awaits the same task.
/// </summary>
public static class UnityServicesBoot
{
    static Task running;

    /// <summary>Await this before touching any Unity Services API.</summary>
    public static async Task Ready()
    {
        if (running == null) running = Start();
        await running;
    }

    static async Task Start()
    {
        try
        {
            await UnityServices.InitializeAsync();
        }
        catch
        {
            running = null;   // failed — let a later caller have another go
            throw;
        }
    }
}
