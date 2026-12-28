namespace AMFixIt.Core.Printing;

/// <summary>Everything the printer checks say. Kept together so the wording tests read all of it.</summary>
public static class PrinterText
{
    public const string Heading = "Printer won't print";

    public const string Checking = "Checking your printers.";

    public const string CouldntRead = "Windows didn't answer when asked about printers, so nothing could be checked. Click Check again in a moment.";

    public const string TryIt = "Print a test page to make sure.";

    // The print service.
    public const string ServiceTitle = "Windows' print service";

    public const string ServiceRunning = "It's running.";

    public const string ServiceStopped = "It has stopped, so nothing can print and Windows can't list your printers. Restarting it usually fixes this.";

    public const string ServiceUnknown = "Windows didn't say whether it's running.";

    public const string ServiceFix = "Restart it";

    public const string ServiceWhatChanges = "AM Fix It will restart Windows' print service. Windows will ask for permission first.";

    // Printers.
    public const string PrintersTitle = "Printers";

    public const string PrintersUnknown = "Windows didn't list its printers, so they couldn't be checked.";

    public const string NoPrinterTitle = "No printer is set up";

    public const string NoPrinter = "Windows doesn't have a printer set up, only ways to save a file instead of printing.";

    public const string NoPrinterHandOff =
        "Switch the printer on and connect it, then open Printer settings and click Add device. Most printers also have an app from their maker that sets them up.";

    public static string PrintersFine(int count) => count == 1 ? "Windows has 1 printer set up." : $"Windows has {count} printers set up.";

    // Where documents go.
    public const string DefaultTitle = "Where documents go";

    public static string DefaultFine(string name) => $"Documents go to {name} unless you choose another printer.";

    public const string NoDefault = "Windows hasn't chosen a printer for documents to go to.";

    public static string GoingToFile(string current, string real) =>
        $"Documents go to {current}, which saves a file instead of printing on paper. If you want to print on {real}, switch to it.";

    public static string ChooseFix(string name) => $"Use {name}";

    public static string ChooseWhatChanges(string name) =>
        $"AM Fix It will make {name} the printer documents go to. Programs that are open may need closing and opening again to notice. You can undo this afterwards.";

    // One printer.
    public static string ReadyTitle(string name) => name;

    public const string Ready = "Windows says it's ready to print.";

    public static string PausedTitle(string name) => $"Printing on {name}";

    public const string Paused = "It has been paused in Windows, so documents wait instead of printing.";

    public const string ResumeFix = "Carry on printing";

    public static string ResumeWhatChanges(string name) => $"AM Fix It will tell {name} to carry on printing. Windows will ask for permission first.";

    public static string OfflineTitle(string name) => $"Offline setting for {name}";

    public const string Offline = "\"Use printer offline\" is ticked, so Windows keeps documents instead of sending them to the printer.";

    public const string OnlineFix = "Use it online";

    public static string OnlineWhatChanges(string name) => $"AM Fix It will untick \"Use printer offline\" for {name}. Windows will ask for permission first.";

    public static string NotAnsweringTitle(string name) => $"Reaching {name}";

    public const string NotAnswering = "AM Fix It tried to reach it over the network and it didn't answer.";

    public const string NotAnsweringHandOff =
        "Check the printer is switched on and not showing an error. If it uses Wi-Fi, make sure it's on the same network as this PC: its screen or a printed network page will say. " +
        "Switching the printer off and on, and then the router, often brings it back.";

    public static string StuckTitle(string name) => $"Documents waiting for {name}";

    public static string Stuck(int count) => count == 1
        ? "1 document has been waiting a long time or has gone wrong, and documents after it wait behind it."
        : $"{count} documents have been waiting a long time or have gone wrong, and documents after them wait behind them.";

    public const string ClearFix = "Clear the queue";

    public const string ClearWhatChanges =
        "AM Fix It will delete every document waiting to print, on every printer, and restart Windows' print service. You'll need to print them again. Windows will ask for permission first.";

    public static string ErrorTitle(string name) => $"What {name} is reporting";

    public static string Error(PrinterError error) => error switch
    {
        PrinterError.LowPaper => "It's low on paper.",
        PrinterError.NoPaper => "It's out of paper.",
        PrinterError.LowInk => "It's low on ink or toner.",
        PrinterError.NoInk => "It's out of ink or toner.",
        PrinterError.DoorOpen => "A door or cover is open.",
        PrinterError.Jammed => "Paper is jammed.",
        PrinterError.OutputFull => "The tray the paper comes out into is full.",
        PrinterError.NeedsService => "It says it needs servicing.",
        _ => "It's reporting a problem.",
    };

    public static string ErrorHandOff(PrinterError error) => error switch
    {
        PrinterError.LowPaper or PrinterError.NoPaper => "Put paper in the tray, then press the printer's OK or Resume button if it has one.",
        PrinterError.LowInk or PrinterError.NoInk => "Replace the cartridge or toner. The printer's screen or its maker's app says which one.",
        PrinterError.DoorOpen => "Close every door and cover until they click.",
        PrinterError.Jammed => "Switch the printer off, gently pull out any stuck paper in the direction it travels, close the covers and switch it on.",
        PrinterError.OutputFull => "Take the printed paper out of the tray.",
        _ => "Check the printer's screen or lights. Its maker's support page explains what they mean.",
    };

    public static string PrinterUnknownTitle(string name) => name;

    public const string FoundByWindows = "Windows found this printer on the network by itself, so AM Fix It can't try to reach it directly. Print a test page to see whether it answers.";

    // Extra buttons.
    public const string TestPage = "Print a test page";

    public static string TestPageSent(string name) => $"A test page was sent to {name}. If nothing comes out within a minute, click Check again.";

    public const string TestPageFailed = "Windows wouldn't send a test page. Click Check again to see why.";

    public const string NoPrinterForTest = "There's no printer to send a test page to.";

    public const string PrinterSettings = "Open printer settings";

    public const string PrinterSettingsAddress = "ms-settings:printers";

    // What Undo will put back.
    public static string Moved(string to, string from) => $"Documents were moved from {from} to {to}.";
}
