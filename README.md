# <img src="docs/Images/AppLogo.png" width="32"> Comic Reader UWP
Comic Reader UWP is a modern Windows comic reader written in C#. It provides core comic reading functionality along with common utilities such as comic library management, search, tagging, rating, and more.

Comic Reader UWP ships with new features and bug fixes from time to time. You can get the latest version from the [Microsoft Store](https://www.microsoft.com/store/apps/9NS9FG32DCP5).

![Comic Reader UWP Screenshot](docs/Images/ComicReaderUWPScreenshot.png)

## Development
Prerequisites:
- Your computer must be running Windows 10, version 22H2 or newer. Windows 11 is recommended.
- Install the latest version of [Visual Studio](https://visualstudio.microsoft.com/downloads/) (the free community edition is sufficient).
  - Install the ".NET desktop development" and "WinUI application development" workloads.
  - Install the latest Windows 11 SDK.
- Install the [XAML Styler](https://marketplace.visualstudio.com/items?itemName=TeamXavalon.XAMLStyler2022) Visual Studio extension.
- Get the code:
    ```
    git clone git@github.com:aicd0/ComicReaderUWP.git
    ```
- Open [ComicReaderUWP.sln](src/ComicReaderUWP.sln) in Visual Studio to build and run the Comic Reader UWP app.

## Plugins
Comic Reader UWP can be extended with plugins (written in C#). See [Comic Reader UWP Plugins](https://github.com/aicd0/ComicReaderUWPPlugins) for more information.

## Contributing
If Comic Reader UWP is not working properly, you can [submit an issue on GitHub](https://github.com/aicd0/ComicReaderUWP/issues/new/choose). If you know how to fix an issue, it is also encouraged to create a [pull request](https://github.com/aicd0/ComicReaderUWP/pulls) for it.

## License
Licensed under the [MIT License](LICENSE.md).
