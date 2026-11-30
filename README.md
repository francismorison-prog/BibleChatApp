# BibleChatApp 📖✨

**BibleChatApp** is a cross-platform .NET MAUI application that combines clean scripture reading with real-time Christian fellowship chat. Built with devotion, it empowers believers to explore the Word of God across multiple public-domain Bible translations and connect with fellow Christians in topical discussion rooms.

---

## ✨ Key Features

1. **Integrated Bible Reader (`MainPage`)**
   - **Translations**: Read scripture in **WEB** (World English Bible), **KJV** (King James Version), **ASV** (American Standard Version), **BBE** (Bible in Basic English), **BSB** (Berean Standard Bible), and **DARBY** (Darby Bible).
   - **Book & Chapter Browser**: Quickly browse all 66 books of the Bible with accurate chapter counts and seamless **Previous / Next** chapter navigation.
   - **Quick Search**: Search specific Bible references instantly (e.g. `John 3:16`, `Romans 8:28-30`).
   - **Interactive Verses**: Tap any individual verse to highlight and share just that verse directly into the chat.

2. **Real-Time Fellowship Chat (`ChatPage`)**
   - **Authentication**: Lightweight Firebase Email/Password Authentication (Sign Up, Sign In, Sign Out, auto-token refresh).
   - **Topic Rooms**: Choose between four fellowship channels:
     - *General Fellowship*
     - *Daily Devotional*
     - *Prayer Requests*
     - *Scripture Study*
   - **Live Sync**: Real-time polling syncs messages across all connected users.
   - **Verse Sharing**: Share verses from the Bible reader to pin them at the top of the chat and discuss them with other believers.

---

## 🔒 Privacy & Transparency Notice for Testers

BibleChatApp is built with transparency and respect for user privacy:
- **Internet Access Only**: The app connects to the internet solely to retrieve public-domain scripture from [bible-api.com](https://bible-api.com) and synchronize fellowship messages via Firebase Realtime Database.
- **Zero Sensitive Permissions**: The app **does not** access, collect, or transmit your contacts, location, camera, microphone, photos, or personal files.

---

## 🚀 Building & Running from Source

### Prerequisites
- [.NET SDK](https://dotnet.microsoft.com/) (.NET 11 or compatible MAUI workload)
- .NET MAUI workload installed (`dotnet workload install maui`)

### Run on Windows
```powershell
dotnet run -f net11.0-windows10.0.19041.0
```

### Run on Android
```powershell
dotnet build -t:Run -f net11.0-android
```
