# ZampGUI3

> **ZampGUI3** is a portable web development environment for **Windows 64-bit** that uses Apache, PHP, MariaDB, phpMyAdmin, Adminer.

[ZampGUI Website](https://zampgui.pubcloud.net/)
[Version](https://zampgui.pubcloud.net/)
[License]
[Platform]

---

## **Description**

ZampGUI3 is a **solution** for web developers who need a **portable** local environment for Windows 64-bit.

---

## **What ZampGUI3 Includes**

| Component       | Version                |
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

## **MariaDB Credentials**

| Field      | Value |
| ---------- | ----- |
| **User**   | `root` |
| **Password** | `root` |

---

## **System Requirements**

- **Operating System**: Windows 11 (64-bit)
- **Disk Space**: ~500 MB (depends on included versions)
- **Permissions**: No administrator permissions required for execution

---

## **Installation and Usage**

### 1️⃣ **Download ZampGUI3**

Download the latest version from: [https://zampgui.pubcloud.net/](https://zampgui.pubcloud.net/)

### 2️⃣ **Extract the Archive**

Extract the ZIP file to a folder of your choice (e.g., `C:\ZampGUI3`)

### 3️⃣ **Run the Program**

Start the **`ZampGUI3_Run.exe`** file in the root of the extracted folder

> **Note**: No installation is required. ZampGUI3 is completely portable!

---

## **Graphical Interface (ZampGUI3)**

The **ZampGUI3** project (this repository) is the **WPF graphical interface** that allows you to:

### **Dashboard**

- View the status of **Apache** and **MariaDB** (started/stopped)
- See the versions of all installed components
- Quickly access settings

### **Server Management**

- **Apache**: Start/Stop/Restart
- **MariaDB**: Start/Stop
- **Virtual Hosts**: Add, modify, remove virtual websites
- **Ports**: Custom HTTP port configuration

### **Configuration Editor**

- Edit **`httpd.conf`** (Apache)
- Edit **`php.ini`** (PHP)
- Edit **`my.ini`** (MariaDB)
- Edit Windows **`hosts`** file

### **WordPress Tools**

- **New Instance**: Create a new WordPress site in a few clicks
- **Save Instance**: Full backup of a WordPress site
- **Restore Instance**: Restore a previous backup
- **Delete Instance**: Remove a WordPress instance

### **Quick Access**

- **phpMyAdmin**: `http://localhost/pma/`
- **Adminer**: `http://localhost/adminer/`
- **PHP Info**: `http://localhost/info.php`

### **Settings**

- PHP version management
- Network and port settings
- Automatic update checking

---

## **Project Structure**

ZampGUI3/
├── App.xaml, App.xaml.cs          # Application entry point
├── MainWindow.xaml, .cs           # Main window with dashboard and controls
├── ConfigManager.cs               # INI configuration file management
├── PathManager.cs                 # Path and environment variable management
├── WordPressManagerWindow.xaml    # WordPress management window
├── OptionsWindow.xaml             # Settings window
├── MessageDialogWindow.xaml       # Custom dialog windows
├── ProcessHelper.cs               # Process management (Apache, MariaDB)
├── ZampGUI3.csproj                # Visual Studio project file
└── icons/                         # Application icons


---

## **Technologies Used**

| Technology      | Version | Usage               |
| --------------- | ------- | ------------------- |
| **C#**          | .NET 8+ | Main language       |
| **WPF**         | -       | Graphical interface |
| **XAML**        | -       | UI definition        |
| **Visual Studio** | 2026  | Recommended IDE     |

## **License**

ZampGUI3 is **free** software for personal and professional use.

---

## **Acknowledgments**

- To the Apache, PHP, and MariaDB communities
- To everyone who uses ZampGUI3 for their projects