// Tiny demo application used to test OnePack bundles.
// - Always writes demo-log.txt into the current working directory.
// - Shows a message box unless "--no-dialog" is passed (useful for automated tests).
#include <windows.h>
#include <string>
#include <fstream>
#include <sstream>
#include <filesystem>

static std::string WideToUtf8(const std::wstring& w) {
    if (w.empty()) return "";
    int n = WideCharToMultiByte(CP_UTF8, 0, w.data(), (int)w.size(), nullptr, 0, nullptr, nullptr);
    std::string s(n, '\0');
    WideCharToMultiByte(CP_UTF8, 0, w.data(), (int)w.size(), s.data(), n, nullptr, nullptr);
    return s;
}

static std::wstring Utf8ToWide(const std::string& s) {
    if (s.empty()) return L"";
    int n = MultiByteToWideChar(CP_UTF8, 0, s.data(), (int)s.size(), nullptr, 0);
    std::wstring w(n, L'\0');
    MultiByteToWideChar(CP_UTF8, 0, s.data(), (int)s.size(), w.data(), n);
    return w;
}

static std::string ReadAllText(const std::wstring& path) {
    std::ifstream f(std::filesystem::path(path), std::ios::binary);
    if (!f) return "";
    std::ostringstream ss;
    ss << f.rdbuf();
    return ss.str();
}

int WINAPI wWinMain(HINSTANCE, HINSTANCE, PWSTR, int) {
    wchar_t cwdBuf[MAX_PATH] = {0};
    GetCurrentDirectoryW(MAX_PATH, cwdBuf);
    std::wstring cwd = cwdBuf;
    std::wstring args = GetCommandLineW();

    // 1) Load the DLL plugin relative to the working directory.
    std::wstring pluginMsg = L"(plugin not loaded)";
    std::wstring pluginPath = cwd + L"\\plugins\\plugin.dll";
    HMODULE plugin = LoadLibraryW(pluginPath.c_str());
    if (plugin) {
        typedef const char* (*GetMsgFn)();
        auto fn = (GetMsgFn)GetProcAddress(plugin, "GetPluginMessage");
        if (fn) pluginMsg = Utf8ToWide(fn());
    } else {
        pluginMsg = L"(LoadLibrary failed: " + pluginPath + L")";
    }

    // 2) Read an asset file and a Unicode-named file.
    std::string asset = ReadAllText(cwd + L"\\assets\\hello.txt");
    while (!asset.empty() && (asset.back() == '\n' || asset.back() == '\r')) asset.pop_back();
    std::string unicodeAsset = ReadAllText(cwd + L"\\\u8d44\u6e90\\\u914d\u7f6e.txt");
    while (!unicodeAsset.empty() && (unicodeAsset.back() == '\n' || unicodeAsset.back() == '\r')) unicodeAsset.pop_back();

    std::wstring report;
    report += L"DemoSuite started successfully\r\n";
    report += L"CommandLine: " + args + L"\r\n";
    report += L"WorkingDir: " + cwd + L"\r\n";
    report += L"Plugin: " + pluginMsg + L"\r\n";
    report += L"Asset: " + Utf8ToWide(asset) + L"\r\n";
    report += L"UnicodeAsset: " + Utf8ToWide(unicodeAsset) + L"\r\n";

    std::ofstream out(std::filesystem::path(cwd + L"\\demo-log.txt"), std::ios::binary | std::ios::trunc);
    out << WideToUtf8(report);
    out.close();

    if (args.find(L"--no-dialog") == std::wstring::npos) {
        MessageBoxW(nullptr, report.c_str(), L"DemoSuite", MB_OK | MB_ICONINFORMATION);
    }
    return 0;
}
