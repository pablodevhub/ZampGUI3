using System;
using System.Diagnostics;
using System.IO;
using ZampGUI3_Console;

class Program
{
    static int Main(string[] args)
    {
        int exitcode = 0;
        Logging log = new Logging();

//#if DEBUG
        //per debuggare da visual studio
        //scommentare if debug 
        //Console.WriteLine("Press a key to continue");
        //Console.WriteLine("Menu Debug → Attach to Process... (o CTRL+ALT+P)");
        //Console.WriteLine("Nella lista, trova il processo nomeprocesso.exe");
        //Console.ReadKey();
//#endif


        // per debuggare senza passare da app ZAMPGUI3
        if (Debugger.IsAttached)
        {
            args = ["wpnewinstance"];
            Environment.SetEnvironmentVariable("ZAMPGUIPATH", @"C:\Users\pablo\Desktop\varie\portable\rollingzampv3\ZampGUI_3.0.5_mio");
            Environment.SetEnvironmentVariable("ZAMPGUIFOLDERNAME", "ZampGUI3");
            Environment.SetEnvironmentVariable("UUID", "mio");
            Environment.SetEnvironmentVariable("CURRENT_VERS", "85");
            Environment.SetEnvironmentVariable("HTTPPORT", "80");
            Environment.SetEnvironmentVariable("MARIADBBIN", @"C:\Users\pablo\Desktop\varie\portable\rollingzampv3\ZampGUI_3.0.5_mio\Apps\mariadb\bin");
        }

        try
        {
            // Verifica se il parametro obbligatorio typeofjob è presente
            if (args == null || args.Length == 0 || (args.Length == 1 && string.IsNullOrEmpty(args[0])))
            {
                Console.Error.WriteLine("Errore: missing argument");
                return 1; // codice di errore
            }

            // Inizializza il logging per il giorno corrente
            log.writeLine("Starting zampgui_console.");

            // Cancellazione dei log più vecchi di 30 giorni
            log.CleanOldLogs(30);

            // Rileva il tipo di job dal primo parametro
            string typeOfJob = args[0].ToLower(); // trasformazione in minuscolo per un confronto uniforme
            log.writeFile($"arg[0]: {typeOfJob}");
            

            // Chiamata delle funzioni specifiche in base al typeofjob
            switch (typeOfJob)
            {
                case "backupdatabases":
                    log.writeLine("starting backup databases");
                    RunBackupDB runBackupDB = new RunBackupDB(args, log);
                    runBackupDB.run();
                    break;
                case "sqlscripts":
                    log.writeLine("starting running sql scripts");
                    RunSQLScripts runSQLScripts = new RunSQLScripts(args, log);
                    runSQLScripts.run();
                    break;
                case "wpnewinstance":
                    log.writeLine("starting wordpress automatic installation");
                    WpNewInstance runWPInstallation = new WpNewInstance(args, log);
                    runWPInstallation.run();
                    break;
                case "wprestoreinstance":
                    log.writeLine("starting wordpress restore instance");
                    WpRestoreInstance wprestore = new WpRestoreInstance(args, log);
                    wprestore.run();
                    break;
                case "wpdeleteinstance":
                    log.writeLine("starting wordpress delete instance");
                    WpDeleteInstance wpdelete = new WpDeleteInstance(args, log);
                    wpdelete.run();
                    break;
                case "wpsaveinstance":
                    log.writeLine("starting wordpress save instance");
                    WpSaveInstance wpsave = new WpSaveInstance(args, log);
                    wpsave.run();
                    break;

                default:
                    log.writeLine($"error");
                    return 2; // codice di errore per job non riconosciuto
            }
        }
        catch (Exception ex)
        {
            // Gestione generica degli errori: scrive l'errore sullo standard error
            log.writeErrorLine(ex.Message);
            exitcode = 99;
        }

        log.writeLine("Press a key to continue...");
        Console.ReadKey();
        return exitcode;
    }


}