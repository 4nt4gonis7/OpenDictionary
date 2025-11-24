# OpenDictionary
![Static Badge](https://img.shields.io/badge/.NET10.0-512BD4)
![Static Badge](https://img.shields.io/badge/C%23-239120)
![Static Badge](https://img.shields.io/badge/Linux-008484)
![Static Badge](https://img.shields.io/badge/Windows-0058FA)

A simple CLI tool using .NET 10.0 to build dictionaries with support for next word suggestions for open source keyboards such as [AOSP Keyboard](https://github.com/sergchil/AOSP-Kayboard-7.1.2), [HeliBoard](https://github.com/Helium314/HeliBoard), [OpenBoard](https://github.com/openboard-team/openboard), etc. Uses Hunspell [dictionaries]((https://github.com/wooorm/dictionaries/tree/main/dictionaries)) for spell checking.

[Here](https://github.com/4nt4gonis7/AOSP_Dictionaries) you can download finished wordlists and dictionaries.

## How to Build
Install [.NET10.0 sdk](https://dotnet.microsoft.com/en-us/download/dotnet/10.0) and [Java](https://www.java.com/en/download/), then check if they are accessible from the terminal
```bash
dotnet --version
java -version
```
Download tool
```bash
git clone https://github.com/4nt4gonis7/OpenDictionary
```
Navigate to the project directory
```bash
cd OpenDictionary
```
And finally, build the tool using the included scripts
```bash
# For Linux
bash ./build.sh

# For Windows
build.bat
```

## Usage
Download the text datasets from https://opus.nlpl.eu/ and extract the archives to the Input/LanguageCode directory. ( Optimal size of text files should be between 15 to 30 GB ) Then navigate to the Release directory
```bash
cd Release
```
And run the tool
```bash
# Linux
./OpenDictionary start LanguageCode

# Windows
OpenDictionary start LanguageCode
```
The whole run will take hours, maybe days.

### Supported Languages:
- English > en
- English (GB) > en-GB
- Slovak > sk
- Czech > cs
- French > fr
- German > de
- Spanish > es



More languages will be added soon.

### Adding new Language:
Adding a new language is easy but there is no guarantee that it will work.

Find spell checker dictionaries for your language from https://github.com/wooorm/dictionaries/blob/main/dictionaries/.
Copy index.aff and index.dic file to the Dictionaries/LanguageCode directory.
Open the config.json in the project root directory and add the properties of your language in the Languages section. If you've done it correctly, your language will appear when you run
```bash
./OpenDictionary languages
```

Optional step: You can add 5 text files to the Dictionaries/LanguageCode directory.
- Offensive.txt - Words that should be marked with flag offensie.
- PossiblyOffensive.txt - Words that shouldn't be suggested by default
- Abbreviations.txt - e.g. CPU, CSS, USD...
- Include.txt - These words spell checker skips e.g. Google, Bitcoin...
- Shortcuts.txt - Words that should be corrected e.g im => I'm, nee => new...

Write one word per line except for shortcuts where the notation is im=I'm