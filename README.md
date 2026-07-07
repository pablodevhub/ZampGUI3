# ZampGUI3

> **ZampGUI3** è un'ambiente di sviluppo web portatile per **Windows 64-bit** che utilizza Apache, PHP, MariaDB, phpMyAdmin, Adminer.

[ZampGUI Website](https://zampgui.pubcloud.net/)  
[Version](https://zampgui.pubcloud.net/)  
\[License\]  
\[Platform\]

---

## **Descrizione**

ZampGUI3 è una **soluzione** per sviluppatori web che necessitano di un ambiente locale **portatile** per Windows 64-bit. 

---

## **Cosa include ZampGUI3**


| Componente       | Versione                |
| ---------------- | ----------------------- |
| **Apache Httpd** | 2.4.67                  |
| **PHP**          | 8.5.7 / 8.4.21 / 8.3.31 |
| **MariaDB**      | 12.3.2                  |
| **Adminer**      | 5.4.2                   |
| **phpMyAdmin**   | 5.2.3                   |
| **Composer**     | 2.10.1                  |
| **XDebug**       | 3.5.1                   |
| **WP-CLI**       | 2.12.0                  |


---

## **Credenziali MariaDB**


| Campo        | Valore |
| ------------ | ------ |
| **Utente**   | `root` |
| **Password** | `root` |


---

## **Requisiti di Sistema**

- **Sistema Operativo**: Windows 11 (64-bit)
- **Spazio su disco**: \~500 MB (dipende dalle versioni incluse)
- **Permessi**: Nessun permesso di amministratore richiesto per l'esecuzione

---

## **Installazione e Utilizzo**

### 1️⃣ **Scarica ZampGUI3**

Scarica l'ultima versione da: [https://zampgui.pubcloud.net/](https://zampgui.pubcloud.net/)

### 2️⃣ **Estrai l'archivio**

Estrai il file ZIP in una cartella di tua scelta (es. `C:\ZampGUI3`)

### 3️⃣ **Esegui il programma**

Avvia il file **`ZampGUI3_Run.exe`** nella root della cartella estratta

> **Nota**: Non è necessario installare nulla. ZampGUI3 è completamente portatile!

---

## **Interfaccia Grafica (ZampGUI3)**

Il progetto **ZampGUI3** (questo repository) è l'**interfaccia grafica WPF** che permette di:

### **Dashboard**

- Visualizzare lo stato di **Apache** e **MariaDB** (avviato/fermo)
- Vedere le versioni di tutti i componenti installati
- Accedere rapidamente alle impostazioni

### **Gestione Server**

- **Apache**: Avvia/Ferma/Riavvia
- **MariaDB**: Avvia/Ferma
- **Host Virtuali**: Aggiungi, modifica, rimuovi siti web virtuali
- **Porte**: Configurazione personalizzata delle porte HTTP

### **Editor di Configurazione**

- Modifica **`httpd.conf`** (Apache)
- Modifica **`php.ini`** (PHP)
- Modifica **`my.ini`** (MariaDB)
- Modifica **`hosts`** di Windows

### **Strumenti WordPress**

- **Nuova Istanza**: Crea un nuovo sito WordPress in pochi click
- **Salva Istanza**: Backup completo di un sito WordPress
- **Ripristina Istanza**: Ripristina un backup precedente
- **Elimina Istanza**: Rimuovi un'istanza WordPress

### **Accesso Rapido**

- **phpMyAdmin**: `http://localhost/pma/`
- **Adminer**: `http://localhost/adminer/`
- **Info PHP**: `http://localhost/info.php`

### **Impostazioni**

- Gestione versioni PHP
- Impostazioni di rete e porte
- Controllo aggiornamenti automatici

---

## **Struttura del Progetto**

```
ZampGUI3/
├── App.xaml, App.xaml.cs          # Punto di ingresso dell'applicazione WPF
├── MainWindow.xaml, .cs           # Finestra principale con dashboard e controlli
├── ConfigManager.cs               # Gestione file di configurazione INI
├── PathManager.cs                 # Gestione percorsi e variabili d'ambiente
├── WordPressManagerWindow.xaml    # Finestra gestione WordPress
├── OptionsWindow.xaml             # Finestra impostazioni
├── MessageDialogWindow.xaml       # Finestre di dialogo personalizzate
├── ProcessHelper.cs               # Gestione processi (Apache, MariaDB)
├── ZampGUI3.csproj                # File progetto Visual Studio
└── icons/                         # Icone dell'applicazione
```

---

## **Tecnologie Utilizzate**


| Tecnologia        | Versione | Utilizzo            |
| ----------------- | -------- | ------------------- |
| **C#**            | .NET 8+  | Lingua principale   |
| **WPF**           | -        | Interfaccia grafica |
| **XAML**          | -        | Definizione UI      |
| **Visual Studio** | 2026     | IDE consigliato     |


## **Licenza**

ZampGUI3 è un software **gratuito** per uso personale e professionale.

---

## **Ringraziamenti**

- Alla community di Apache, PHP e MariaDB
- A chi utilizza ZampGUI3 per i propri progetti