// NestPack bundle launcher stub.
// A tiny native Win32 executable. The packer appends a compressed payload + footer,
// optionally patches the icon and version resources, and ships the result as a
// single self-contained EXE.
//
// First launch: verify, stage payload into %LOCALAPPDATA%\NestPack\Cache\<hash>,
// show a small progress window if staging takes long enough to notice, then launch.
// Later launches: jump straight to the cached main executable.

#ifndef NOMINMAX
#define NOMINMAX
#endif
#ifndef UNICODE
#define UNICODE
#endif
#ifndef _UNICODE
#define _UNICODE
#endif
#define _WIN32_WINNT 0x0A00
#define WINVER 0x0A00

#include <windows.h>
#include <shlobj.h>
#include <shellapi.h>
#include <bcrypt.h>
#include <dwmapi.h>

#include <objidl.h>
#include <gdiplus.h>

#include <algorithm>
#include <atomic>
#include <cstdarg>
#include <cstdint>
#include <cstdio>
#include <cstring>
#include <string>
#include <vector>

#include "miniz_tinfl.h"

// ---------------------------------------------------------------------------
// Format constants (must match src/NestPack.Gui/Bundle/BundleFormat.cs)
// ---------------------------------------------------------------------------
static const uint64_t kFooterSize = 96;
static const uint64_t kArchiveHeaderSize = 64;
static const uint64_t kManifestHeaderSize = 48;
static const uint64_t kEntryHeaderSize = 48;
static const uint64_t kMaxManifestSize = 256ULL * 1024 * 1024;
static const uint64_t kMaxFileSize = 2ULL * 1024 * 1024 * 1024;
static const uint32_t kMaxEntries = 2000000;

static const char kFooterMagic[8] = {'N', 'E', 'S', 'T', 'P', 'K', 'F', '1'};
static const char kArchiveMagic[8] = {'N', 'E', 'S', 'T', 'P', 'K', '0', '1'};
static const char kManifestMagic[8] = {'N', 'E', 'S', 'T', 'M', 'A', 'N', '1'};

static const uint32_t kAttrMask =
    FILE_ATTRIBUTE_READONLY | FILE_ATTRIBUTE_HIDDEN | FILE_ATTRIBUTE_SYSTEM |
    FILE_ATTRIBUTE_ARCHIVE | FILE_ATTRIBUTE_NOT_CONTENT_INDEXED;

// ---------------------------------------------------------------------------
// Small utilities
// ---------------------------------------------------------------------------
static HINSTANCE g_hInstance = nullptr;
static bool g_zh = false;
static bool g_darkTheme = false;

// Index into the 33-language table (same order as NestPack's Languages.All):
// 0 en, 1 zh-Hans, 2 zh-Hant, 3 ja, 4 ko, 5 es, ... 32 vi.
static int g_lang = 0;

static int ResolveLangId() {
    LANGID id = GetUserDefaultUILanguage();
    switch (PRIMARYLANGID(id)) {
        case LANG_CHINESE:
            return (SUBLANGID(id) == SUBLANG_CHINESE_SIMPLIFIED ||
                    SUBLANGID(id) == SUBLANG_CHINESE_SINGAPORE) ? 1 : 2;
        case LANG_ENGLISH: return 0;
        case LANG_JAPANESE: return 3;
        case LANG_KOREAN: return 4;
        case LANG_SPANISH: return 5;
        case LANG_FRENCH: return 6;
        case LANG_GERMAN: return 7;
        case LANG_ITALIAN: return 8;
        case LANG_PORTUGUESE:
            return SUBLANGID(id) == SUBLANG_PORTUGUESE_BRAZILIAN ? 9 : 10;
        case LANG_RUSSIAN: return 11;
        case LANG_UKRAINIAN: return 12;
        case LANG_POLISH: return 13;
        case LANG_DUTCH: return 14;
        case LANG_SWEDISH: return 15;
        case LANG_DANISH: return 16;
        case LANG_NORWEGIAN: return 17;
        case LANG_FINNISH: return 18;
        case LANG_CZECH: return 19;
        case LANG_SLOVAK: return 20;
        case LANG_HUNGARIAN: return 21;
        case LANG_ROMANIAN: return 22;
        case LANG_BULGARIAN: return 23;
        case LANG_GREEK: return 24;
        case LANG_TURKISH: return 25;
        case LANG_ARABIC: return 26;
        case LANG_HEBREW: return 27;
        case LANG_HINDI: return 28;
        case LANG_INDONESIAN: return 29;
        case LANG_MALAY: return 30;
        case LANG_THAI: return 31;
        case LANG_VIETNAMESE: return 32;
        default: return 0;
    }
}

static const wchar_t* SplashFontFamily() {
    switch (g_lang) {
        case 1:
        case 2: return L"Microsoft YaHei UI";
        case 3: return L"Yu Gothic UI";
        case 4: return L"Malgun Gothic";
        case 28: return L"Nirmala UI";
        case 31: return L"Leelawadee UI";
        default: return L"Segoe UI";
    }
}

#include "stub_locales.inc"

static const wchar_t* L(const wchar_t* zh, const wchar_t* en) {
    if (g_lang == 1) return zh;
    if (g_lang >= 2) {
        const wchar_t* t = StubLocate(en);
        if (t) return t;
    }
    return en;
}

static std::wstring WinErr(DWORD code) {
    LPWSTR msg = nullptr;
    DWORD n = FormatMessageW(
        FORMAT_MESSAGE_ALLOCATE_BUFFER | FORMAT_MESSAGE_FROM_SYSTEM | FORMAT_MESSAGE_IGNORE_INSERTS,
        nullptr, code, MAKELANGID(LANG_NEUTRAL, SUBLANG_DEFAULT), (LPWSTR)&msg, 0, nullptr);
    std::wstring s;
    if (n && msg) s.assign(msg, n);
    if (msg) LocalFree(msg);
    while (!s.empty() && (s.back() == L'\r' || s.back() == L'\n' || s.back() == L' ')) s.pop_back();
    if (s.empty()) {
        wchar_t buf[64];
        swprintf(buf, 64, L"Win32 error %lu", (unsigned long)code);
        s = buf;
    }
    return s;
}

static std::wstring NumStr(uint64_t v) {
    wchar_t buf[32];
    swprintf(buf, 32, L"%llu", (unsigned long long)v);
    return buf;
}

static uint16_t Rd16(const uint8_t* p) { uint16_t v; memcpy(&v, p, 2); return v; }
static uint32_t Rd32(const uint8_t* p) { uint32_t v; memcpy(&v, p, 4); return v; }
static uint64_t Rd64(const uint8_t* p) { uint64_t v; memcpy(&v, p, 8); return v; }

static bool Utf8ToWide(const std::string& s, std::wstring& out) {
    out.clear();
    if (s.empty()) return true;
    if (s.size() > 0x7FFFFFFF) return false;
    int n = MultiByteToWideChar(CP_UTF8, MB_ERR_INVALID_CHARS, s.data(), (int)s.size(), nullptr, 0);
    if (n <= 0) return false;
    out.resize((size_t)n);
    MultiByteToWideChar(CP_UTF8, MB_ERR_INVALID_CHARS, s.data(), (int)s.size(), out.data(), n);
    return true;
}

static std::string WideToUtf8(const std::wstring& s) {
    if (s.empty()) return std::string();
    int n = WideCharToMultiByte(CP_UTF8, 0, s.data(), (int)s.size(), nullptr, 0, nullptr, nullptr);
    if (n <= 0) return std::string();
    std::string out((size_t)n, '\0');
    WideCharToMultiByte(CP_UTF8, 0, s.data(), (int)s.size(), out.data(), n, nullptr, nullptr);
    return out;
}

static std::wstring HexString(const uint8_t* data, size_t len) {
    static const wchar_t* digits = L"0123456789abcdef";
    std::wstring out;
    out.resize(len * 2);
    for (size_t i = 0; i < len; ++i) {
        out[i * 2] = digits[data[i] >> 4];
        out[i * 2 + 1] = digits[data[i] & 0xF];
    }
    return out;
}

static std::wstring GetModulePath() {
    std::wstring buf(1024, L'\0');
    for (;;) {
        DWORD n = GetModuleFileNameW(nullptr, buf.data(), (DWORD)buf.size());
        if (n == 0) return L"";
        if (n < buf.size() - 1) {
            buf.resize(n);
            return buf;
        }
        if (buf.size() >= 32768) return L"";
        buf.resize(buf.size() * 2);
    }
}

static bool ReadDarkTheme() {
    DWORD value = 1, size = sizeof(value);
    if (RegGetValueW(HKEY_CURRENT_USER,
                     L"Software\\Microsoft\\Windows\\CurrentVersion\\Themes\\Personalize",
                     L"AppsUseLightTheme", RRF_RT_REG_DWORD, nullptr, &value, &size) == ERROR_SUCCESS) {
        return value == 0;
    }
    return false;
}

// ---------------------------------------------------------------------------
// CRC32 (IEEE, same as zlib / System.IO.Hashing.Crc32)
// ---------------------------------------------------------------------------
static const uint32_t* CrcTable() {
    static uint32_t table[256];
    static bool initialized = []() {
        for (uint32_t i = 0; i < 256; ++i) {
            uint32_t c = i;
            for (int k = 0; k < 8; ++k) c = (c & 1) ? (0xEDB88320u ^ (c >> 1)) : (c >> 1);
            table[i] = c;
        }
        return true;
    }();
    (void)initialized;
    return table;
}

static uint32_t Crc32Update(uint32_t state, const uint8_t* data, size_t len) {
    const uint32_t* t = CrcTable();
    for (size_t i = 0; i < len; ++i) state = t[(state ^ data[i]) & 0xFF] ^ (state >> 8);
    return state;
}

static uint32_t Crc32Final(uint32_t state) { return ~state; }

// ---------------------------------------------------------------------------
// File I/O helpers
// ---------------------------------------------------------------------------
static bool ReadAt(HANDLE h, uint64_t offset, void* buf, size_t len) {
    uint8_t* p = (uint8_t*)buf;
    size_t done = 0;
    while (done < len) {
        LARGE_INTEGER li;
        li.QuadPart = (LONGLONG)(offset + done);
        if (!SetFilePointerEx(h, li, nullptr, FILE_BEGIN)) return false;
        DWORD want = (DWORD)std::min<size_t>(len - done, 1u << 30);
        DWORD got = 0;
        if (!ReadFile(h, p + done, want, &got, nullptr) || got == 0) return false;
        done += got;
    }
    return true;
}

static bool WriteAll(HANDLE h, const void* data, size_t len) {
    const uint8_t* p = (const uint8_t*)data;
    size_t done = 0;
    while (done < len) {
        DWORD want = (DWORD)std::min<size_t>(len - done, 1u << 30);
        DWORD wrote = 0;
        if (!WriteFile(h, p + done, want, &wrote, nullptr) || wrote == 0) return false;
        done += wrote;
    }
    return true;
}

static bool WriteFileSimple(const std::wstring& path, const std::string& data) {
    HANDLE h = CreateFileW(path.c_str(), GENERIC_WRITE, 0, nullptr, CREATE_ALWAYS, FILE_ATTRIBUTE_NORMAL, nullptr);
    if (h == INVALID_HANDLE_VALUE) return false;
    bool ok = WriteAll(h, data.data(), data.size());
    CloseHandle(h);
    return ok;
}

static std::wstring LongPath(const std::wstring& p) {
    if (p.size() >= 4 && p.compare(0, 4, L"\\\\?\\") == 0) return p;
    if (p.size() >= 2 && p[0] == L'\\' && p[1] == L'\\') return L"\\\\?\\UNC\\" + p.substr(2);
    return L"\\\\?\\" + p;
}

static bool EnsureDirTree(const std::wstring& path) {
    if (path.empty()) return false;
    std::wstring lp = LongPath(path);
    // Walk separators (skip "\\?\C:\").
    for (size_t i = 4; i < lp.size(); ++i) {
        if (lp[i] == L'\\' && i > 6) {
            std::wstring sub = lp.substr(0, i);
            if (!CreateDirectoryW(sub.c_str(), nullptr) && GetLastError() != ERROR_ALREADY_EXISTS) return false;
        }
    }
    if (!CreateDirectoryW(lp.c_str(), nullptr) && GetLastError() != ERROR_ALREADY_EXISTS) return false;
    DWORD attr = GetFileAttributesW(lp.c_str());
    return attr != INVALID_FILE_ATTRIBUTES && (attr & FILE_ATTRIBUTE_DIRECTORY) != 0;
}

static void DeleteTree(const std::wstring& path) {
    std::wstring lp = LongPath(path);
    DWORD attr = GetFileAttributesW(lp.c_str());
    if (attr == INVALID_FILE_ATTRIBUTES) return;
    if (!(attr & FILE_ATTRIBUTE_DIRECTORY)) {
        SetFileAttributesW(lp.c_str(), FILE_ATTRIBUTE_NORMAL);
        DeleteFileW(lp.c_str());
        return;
    }
    WIN32_FIND_DATAW fd;
    HANDLE f = FindFirstFileW((lp + L"\\*").c_str(), &fd);
    if (f != INVALID_HANDLE_VALUE) {
        do {
            if (wcscmp(fd.cFileName, L".") == 0 || wcscmp(fd.cFileName, L"..") == 0) continue;
            std::wstring child = lp + L"\\" + fd.cFileName;
            if ((fd.dwFileAttributes & FILE_ATTRIBUTE_DIRECTORY) &&
                !(fd.dwFileAttributes & FILE_ATTRIBUTE_REPARSE_POINT)) {
                DeleteTree(child);
            } else {
                SetFileAttributesW(child.c_str(), FILE_ATTRIBUTE_NORMAL);
                DeleteFileW(child.c_str());
            }
        } while (FindNextFileW(f, &fd));
        FindClose(f);
    }
    SetFileAttributesW(lp.c_str(), FILE_ATTRIBUTE_NORMAL);
    RemoveDirectoryW(lp.c_str());
}

// ---------------------------------------------------------------------------
// SHA-256 via BCrypt
// ---------------------------------------------------------------------------
static bool Sha256Range(HANDLE hFile, uint64_t offset, uint64_t length, uint8_t out[32]) {
    BCRYPT_ALG_HANDLE alg = nullptr;
    BCRYPT_HASH_HANDLE hash = nullptr;
    std::vector<uint8_t> obj;
    std::vector<uint8_t> buf;
    bool ok = false;
    do {
        if (!BCRYPT_SUCCESS(BCryptOpenAlgorithmProvider(&alg, BCRYPT_SHA256_ALGORITHM, nullptr, 0))) break;
        DWORD objLen = 0, got = 0;
        if (!BCRYPT_SUCCESS(BCryptGetProperty(alg, BCRYPT_OBJECT_LENGTH, (PUCHAR)&objLen, sizeof(objLen), &got, 0))) break;
        obj.resize(objLen);
        if (!BCRYPT_SUCCESS(BCryptCreateHash(alg, &hash, obj.data(), objLen, nullptr, 0, 0))) break;
        buf.resize(1u << 20);
        uint64_t remaining = length, pos = offset;
        while (remaining > 0) {
            size_t chunk = (size_t)std::min<uint64_t>(remaining, buf.size());
            if (!ReadAt(hFile, pos, buf.data(), chunk)) break;
            if (!BCRYPT_SUCCESS(BCryptHashData(hash, buf.data(), (ULONG)chunk, 0))) break;
            pos += chunk;
            remaining -= chunk;
        }
        if (remaining != 0) break;
        if (!BCRYPT_SUCCESS(BCryptFinishHash(hash, out, 32, 0))) break;
        ok = true;
    } while (false);
    if (hash) BCryptDestroyHash(hash);
    if (alg) BCryptCloseAlgorithmProvider(alg, 0);
    return ok;
}

// ---------------------------------------------------------------------------
// Relative path validation (defense in depth against zip-slip style paths)
// ---------------------------------------------------------------------------
static bool IsReservedDeviceName(const std::wstring& segment) {
    std::wstring base = segment;
    size_t dot = base.find(L'.');
    if (dot != std::wstring::npos) base = base.substr(0, dot);
    for (auto& c : base) c = (wchar_t)towupper(c);
    if (base == L"CON" || base == L"PRN" || base == L"AUX" || base == L"NUL") return true;
    if (base.size() == 4 && (base.compare(0, 3, L"COM") == 0 || base.compare(0, 3, L"LPT") == 0)) {
        wchar_t d = base[3];
        if (d >= L'1' && d <= L'9') return true;
    }
    return false;
}

static bool SanitizeRelPath(const std::wstring& input, std::wstring& out) {
    out.clear();
    if (input.empty() || input.size() > 16000) return false;
    std::wstring s = input;
    for (auto& c : s) {
        if (c == L'/') c = L'\\';
    }
    if (s.front() == L'\\') return false;
    size_t pos = 0;
    std::wstring result;
    while (pos <= s.size()) {
        size_t next = s.find(L'\\', pos);
        if (next == std::wstring::npos) next = s.size();
        std::wstring seg = s.substr(pos, next - pos);
        if (seg.empty() || seg.size() > 255) return false;
        if (seg == L"." || seg == L"..") return false;
        if (seg.back() == L' ' || seg.back() == L'.') return false;
        for (wchar_t c : seg) {
            if (c < 32 || wcschr(L"<>:\"|?*", c) != nullptr) return false;
        }
        if (IsReservedDeviceName(seg)) return false;
        if (!result.empty()) result += L'\\';
        result += seg;
        if (next == s.size()) break;
        pos = next + 1;
    }
    if (result.empty() || result.size() > 30000) return false;
    out = std::move(result);
    return true;
}

// ---------------------------------------------------------------------------
// Bundle format structures
// ---------------------------------------------------------------------------
struct Entry {
    uint8_t type = 0;  // 0 = file, 1 = directory
    uint8_t flags = 0; // bit 0 = raw deflate
    uint32_t crc = 0;
    uint64_t offset = 0;
    uint64_t size = 0;
    uint64_t compressedSize = 0;
    uint64_t lastWrite = 0;
    uint32_t attributes = 0;
    std::wstring path;
};

struct BundleInfo {
    std::wstring appName;
    std::wstring appVersion;
    std::wstring mainExe;
    uint32_t options = 0;
    uint64_t totalSize = 0;
    uint32_t fileCount = 0;
    std::vector<Entry> entries;
    uint8_t sha[32] = {};
    std::wstring shaHex;
    std::wstring shaShort;
    uint64_t archiveOffset = 0;
    uint64_t archiveSize = 0;
};

static bool LoadBundleInfo(const std::wstring& exePath, BundleInfo& out, std::wstring& err) {
    HANDLE h = CreateFileW(exePath.c_str(), GENERIC_READ, FILE_SHARE_READ | FILE_SHARE_WRITE | FILE_SHARE_DELETE,
                           nullptr, OPEN_EXISTING, FILE_ATTRIBUTE_NORMAL, nullptr);
    if (h == INVALID_HANDLE_VALUE) {
        err = std::wstring(L(L"无法读取程序文件：", L"Cannot open the bundle executable: ")) + WinErr(GetLastError());
        return false;
    }
    bool ok = false;
    uint64_t fileSize = 0;
    std::vector<uint8_t> manifest;
    do {
        LARGE_INTEGER fs;
        if (!GetFileSizeEx(h, &fs) || fs.QuadPart < (LONGLONG)(kFooterSize + kArchiveHeaderSize)) {
            err = L(L"这不是有效的 NestPack 单文件程序（缺少数据）。", L"This is not a valid NestPack bundle (missing payload).");
            break;
        }
        fileSize = (uint64_t)fs.QuadPart;

        uint8_t footer[kFooterSize];
        if (!ReadAt(h, fileSize - kFooterSize, footer, kFooterSize) || memcmp(footer, kFooterMagic, 8) != 0 ||
            Rd32(footer + 8) != 1) {
            err = L(L"这不是有效的 NestPack 单文件程序，或文件末尾已损坏。", L"This is not a valid NestPack bundle, or its footer is damaged.");
            break;
        }
        uint64_t stubSize = Rd64(footer + 16);
        uint64_t archiveSize = Rd64(footer + 24);
        uint64_t totalSize = Rd64(footer + 32);
        if (stubSize == 0 || archiveSize < kArchiveHeaderSize || totalSize != fileSize ||
            stubSize > totalSize || archiveSize > totalSize - stubSize ||
            totalSize - stubSize - archiveSize != kFooterSize) {
            err = L(L"安装包结构损坏：大小信息不一致。", L"Bundle is corrupted: size fields do not match.");
            break;
        }
        memcpy(out.sha, footer + 40, 32);
        out.shaHex = HexString(out.sha, 32);
        out.shaShort = out.shaHex.substr(0, 32);
        out.archiveOffset = stubSize;
        out.archiveSize = archiveSize;

        uint8_t ah[kArchiveHeaderSize];
        if (!ReadAt(h, stubSize, ah, kArchiveHeaderSize) || memcmp(ah, kArchiveMagic, 8) != 0 || Rd32(ah + 8) != 1) {
            err = L(L"安装包数据头无效。", L"Bundle payload header is invalid.");
            break;
        }
        uint32_t entryCount = Rd32(ah + 16);
        uint64_t manifestOffset = Rd64(ah + 24);
        uint64_t manifestSize = Rd64(ah + 32);
        uint64_t archiveSizeHdr = Rd64(ah + 40);
        if (entryCount > kMaxEntries || archiveSizeHdr != archiveSize || manifestOffset < kArchiveHeaderSize ||
            manifestSize < kManifestHeaderSize || manifestOffset > archiveSize ||
            manifestSize > archiveSize - manifestOffset || manifestSize > kMaxManifestSize) {
            err = L(L"安装包目录信息无效。", L"Bundle manifest location is invalid.");
            break;
        }
        manifest.resize((size_t)manifestSize);
        if (!ReadAt(h, stubSize + manifestOffset, manifest.data(), manifest.size()) ||
            memcmp(manifest.data(), kManifestMagic, 8) != 0 || Rd32(manifest.data() + 8) != 1) {
            err = L(L"安装包目录数据无效。", L"Bundle manifest is invalid.");
            break;
        }
        const uint8_t* m = manifest.data();
        uint32_t mEntries = Rd32(m + 12);
        uint32_t nameLen = Rd32(m + 16), exeLen = Rd32(m + 20), verLen = Rd32(m + 24);
        out.options = Rd32(m + 28);
        uint64_t declaredTotal = Rd64(m + 32);
        if (mEntries != entryCount) {
            err = L(L"安装包目录条目数不一致。", L"Bundle manifest entry count is inconsistent.");
            break;
        }
        uint64_t pos = kManifestHeaderSize;
        auto readStr = [&](uint32_t len, std::wstring& dst) -> bool {
            if (len > 1u << 20 || pos + len > manifest.size()) return false;
            if (!Utf8ToWide(std::string((const char*)m + pos, len), dst)) return false;
            pos += len;
            return true;
        };
        std::wstring appName, mainExe, appVersion;
        if (!readStr(nameLen, appName) || !readStr(exeLen, mainExe) || !readStr(verLen, appVersion)) {
            err = L(L"安装包元数据损坏。", L"Bundle metadata is corrupted.");
            break;
        }
        if (!SanitizeRelPath(mainExe, out.mainExe)) {
            err = L(L"安装包中的主程序路径无效。", L"The main executable path in this bundle is invalid.");
            break;
        }
        // Normalize app name for display / ready marker.
        for (auto& c : appName) {
            if (c < 32 || c == 0x7F) c = L' ';
        }
        while (!appName.empty() && appName.front() == L' ') appName.erase(appName.begin());
        while (!appName.empty() && appName.back() == L' ') appName.pop_back();
        if (appName.size() > 80) appName.resize(80);
        if (appName.empty()) appName = L"Application";
        if (appVersion.size() > 64) appVersion.resize(64);
        out.appName = appName;
        out.appVersion = appVersion;

        uint32_t files = 0;
        uint64_t total = 0;
        bool mainFound = false;
        out.entries.clear();
        out.entries.reserve(entryCount);
        bool parseOk = true;
        for (uint32_t i = 0; i < entryCount; ++i) {
            if (pos + kEntryHeaderSize > manifest.size()) { parseOk = false; break; }
            const uint8_t* e = m + pos;
            pos += kEntryHeaderSize;
            Entry ent;
            ent.type = e[0];
            ent.flags = e[1];
            ent.crc = Rd32(e + 4);
            ent.offset = Rd64(e + 8);
            ent.size = Rd64(e + 16);
            ent.compressedSize = Rd64(e + 24);
            ent.lastWrite = Rd64(e + 32);
            ent.attributes = Rd32(e + 40) & kAttrMask;
            uint16_t pathLen = Rd16(e + 44);
            if (ent.type > 1 || (ent.flags & ~1u) != 0 || pos + pathLen > manifest.size()) { parseOk = false; break; }
            std::wstring rawPath;
            if (!Utf8ToWide(std::string((const char*)m + pos, pathLen), rawPath)) { parseOk = false; break; }
            pos += pathLen;
            if (!SanitizeRelPath(rawPath, ent.path)) { parseOk = false; break; }
            if (ent.type == 0) {
                if (ent.size > kMaxFileSize || ent.compressedSize > kMaxFileSize) { parseOk = false; break; }
                if ((ent.flags & 1) == 0 && ent.compressedSize != ent.size) { parseOk = false; break; }
                if (ent.offset < kArchiveHeaderSize || ent.offset > manifestOffset ||
                    ent.compressedSize > manifestOffset - ent.offset) { parseOk = false; break; }
                if (ent.size > 0 && ent.compressedSize == 0) { parseOk = false; break; }
                ++files;
                total += ent.size;
                if (_wcsicmp(ent.path.c_str(), out.mainExe.c_str()) == 0) mainFound = true;
            } else {
                if (ent.size != 0 || ent.compressedSize != 0) { parseOk = false; break; }
            }
            out.entries.push_back(std::move(ent));
        }
        if (!parseOk || !mainFound || total != declaredTotal) {
            err = L(L"安装包文件列表损坏。", L"Bundle file list is corrupted.");
            break;
        }
        out.fileCount = files;
        out.totalSize = total;
        ok = true;
    } while (false);
    CloseHandle(h);
    return ok;
}

// ---------------------------------------------------------------------------
// Cache handling
// ---------------------------------------------------------------------------
static std::wstring GetCacheRoot() {
    PWSTR p = nullptr;
    std::wstring result;
    if (SUCCEEDED(SHGetKnownFolderPath(FOLDERID_LocalAppData, KF_FLAG_CREATE, nullptr, &p)) && p) {
        result = p;
    }
    if (p) CoTaskMemFree(p);
    if (result.empty()) {
        wchar_t buf[1024];
        DWORD n = GetEnvironmentVariableW(L"LOCALAPPDATA", buf, 1024);
        if (n > 0 && n < 1024) result.assign(buf, n);
    }
    if (result.empty()) return L"";
    if (result.back() == L'\\') result.pop_back();
    return result + L"\\NestPack\\Cache";
}

static bool IsCacheReady(const std::wstring& cacheDir, const std::wstring& shaHex, const std::wstring& mainExe) {
    std::wstring marker = cacheDir + L"\\.ready";
    HANDLE h = CreateFileW(marker.c_str(), GENERIC_READ, FILE_SHARE_READ | FILE_SHARE_WRITE | FILE_SHARE_DELETE,
                           nullptr, OPEN_EXISTING, FILE_ATTRIBUTE_NORMAL, nullptr);
    if (h == INVALID_HANDLE_VALUE) return false;
    char buf[256] = {};
    DWORD got = 0;
    ReadFile(h, buf, sizeof(buf) - 1, &got, nullptr);
    CloseHandle(h);
    std::string s(buf, got);
    size_t nl = s.find('\n');
    if (nl == std::string::npos) return false;
    std::string first = s.substr(0, nl);
    while (!first.empty() && first.back() == '\r') first.pop_back();
    if (first != WideToUtf8(shaHex)) return false;
    std::wstring exe = cacheDir + L"\\" + mainExe;
    DWORD attr = GetFileAttributesW(LongPath(exe).c_str());
    return attr != INVALID_FILE_ATTRIBUTES && (attr & FILE_ATTRIBUTE_DIRECTORY) == 0;
}

// ---------------------------------------------------------------------------
// Extraction
// ---------------------------------------------------------------------------
struct ExtractContext {
    std::wstring exePath;
    std::wstring cacheDir;
    std::wstring partialDir;
    const BundleInfo* bundle = nullptr;
    HANDLE hThread = nullptr;
    HWND hwnd = nullptr;
    std::atomic<uint64_t> processedBytes{0};
    std::atomic<LONG> filesDone{0};
    std::atomic<bool> failed{false};
    std::atomic<bool> done{false};
    std::wstring error;
};

static ExtractContext* g_ctx = nullptr;

static bool ExtractToCache(ExtractContext* ctx, std::wstring& err) {
    const BundleInfo& b = *ctx->bundle;
    HANDLE hExe = INVALID_HANDLE_VALUE;
    bool ok = false;
    std::wstring target, parent, longTarget, longParent;

    hExe = CreateFileW(ctx->exePath.c_str(), GENERIC_READ,
                       FILE_SHARE_READ | FILE_SHARE_WRITE | FILE_SHARE_DELETE, nullptr, OPEN_EXISTING,
                       FILE_ATTRIBUTE_NORMAL | FILE_FLAG_SEQUENTIAL_SCAN, nullptr);
    if (hExe == INVALID_HANDLE_VALUE) {
        err = std::wstring(L(L"无法读取安装包：", L"Cannot open bundle: ")) + WinErr(GetLastError());
        goto done;
    }

    {
        uint8_t digest[32] = {};
        if (!Sha256Range(hExe, b.archiveOffset, b.archiveSize, digest)) {
            err = L(L"校验安装包时读取出错。", L"Failed to read the bundle while verifying it.");
            goto done;
        }
        if (memcmp(digest, b.sha, 32) != 0) {
            err = L(L"安装包完整性校验失败，文件可能已损坏。", L"Bundle integrity check failed. The file may be corrupted.");
            goto done;
        }
    }

    if (!EnsureDirTree(ctx->partialDir)) {
        err = std::wstring(L(L"无法创建缓存目录：", L"Cannot create cache directory: ")) + WinErr(GetLastError());
        goto done;
    }

    for (size_t i = 0; i < b.entries.size(); ++i) {
        const Entry& e = b.entries[i];
        target = ctx->partialDir + L"\\" + e.path;
        longTarget = LongPath(target);

        if (e.type == 1) {
            if (!EnsureDirTree(target)) {
                err = std::wstring(L(L"无法创建文件夹：", L"Cannot create folder: ")) + e.path + L" (" + WinErr(GetLastError()) + L")";
                goto done;
            }
            continue;
        }

        {
            size_t slash = target.find_last_of(L'\\');
            if (slash != std::wstring::npos) {
                parent = target.substr(0, slash);
                if (!EnsureDirTree(parent)) {
                    err = std::wstring(L(L"无法创建文件夹：", L"Cannot create folder: ")) + parent + L" (" + WinErr(GetLastError()) + L")";
                    goto done;
                }
            }
        }

        HANDLE hOut = CreateFileW(longTarget.c_str(), GENERIC_WRITE, 0, nullptr, CREATE_ALWAYS,
                                  FILE_ATTRIBUTE_NORMAL, nullptr);
        if (hOut == INVALID_HANDLE_VALUE) {
            err = std::wstring(L(L"无法写入文件：", L"Cannot write file: ")) + e.path + L" (" + WinErr(GetLastError()) + L")";
            goto done;
        }

        bool writeOk = true;
        uint32_t crcState = 0xFFFFFFFFu;

        if (e.flags & 1) {
            // Raw deflate stream.
            if (e.size > 0) {
                try {
                    std::vector<uint8_t> comp((size_t)e.compressedSize);
                    std::vector<uint8_t> raw((size_t)e.size);
                    if (!ReadAt(hExe, b.archiveOffset + e.offset, comp.data(), comp.size())) {
                        err = L(L"读取安装包数据失败。", L"Failed to read bundle data.");
                        writeOk = false;
                    } else {
                        size_t res = tinfl_decompress_mem_to_mem(raw.data(), raw.size(), comp.data(), comp.size(), 0);
                        if (res == TINFL_DECOMPRESS_MEM_TO_MEM_FAILED || res != raw.size()) {
                            err = std::wstring(L(L"解压文件失败：", L"Failed to decompress: ")) + e.path;
                            writeOk = false;
                        } else {
                            crcState = Crc32Update(crcState, raw.data(), raw.size());
                            size_t off = 0;
                            while (off < raw.size()) {
                                size_t chunk = std::min<size_t>(raw.size() - off, 4u << 20);
                                if (!WriteAll(hOut, raw.data() + off, chunk)) {
                                    err = std::wstring(L(L"写入文件失败：", L"Failed to write file: ")) + e.path + L" (" + WinErr(GetLastError()) + L")";
                                    writeOk = false;
                                    break;
                                }
                                off += chunk;
                                ctx->processedBytes.fetch_add(chunk, std::memory_order_relaxed);
                            }
                        }
                    }
                } catch (const std::bad_alloc&) {
                    err = std::wstring(L(L"内存不足，无法解压：", L"Not enough memory to decompress: ")) + e.path;
                    writeOk = false;
                }
            }
        } else {
            // Stored raw.
            uint64_t remaining = e.size, off = 0;
            std::vector<uint8_t> buf((size_t)std::min<uint64_t>(std::max<uint64_t>(remaining, 1), 1u << 20));
            while (remaining > 0) {
                size_t chunk = (size_t)std::min<uint64_t>(remaining, buf.size());
                if (!ReadAt(hExe, b.archiveOffset + e.offset + off, buf.data(), chunk)) {
                    err = L(L"读取安装包数据失败。", L"Failed to read bundle data.");
                    writeOk = false;
                    break;
                }
                crcState = Crc32Update(crcState, buf.data(), chunk);
                if (!WriteAll(hOut, buf.data(), chunk)) {
                    err = std::wstring(L(L"写入文件失败：", L"Failed to write file: ")) + e.path + L" (" + WinErr(GetLastError()) + L")";
                    writeOk = false;
                    break;
                }
                off += chunk;
                remaining -= chunk;
                ctx->processedBytes.fetch_add(chunk, std::memory_order_relaxed);
            }
        }

        if (writeOk) {
            uint32_t crc = Crc32Final(crcState);
            if (crc != e.crc) {
                err = std::wstring(L(L"文件校验失败：", L"File checksum mismatch: ")) + e.path;
                writeOk = false;
            }
        }
        if (writeOk && e.lastWrite != 0) {
            FILETIME ft;
            ft.dwLowDateTime = (DWORD)(e.lastWrite & 0xFFFFFFFFu);
            ft.dwHighDateTime = (DWORD)(e.lastWrite >> 32);
            SetFileTime(hOut, nullptr, nullptr, &ft);
        }
        CloseHandle(hOut);
        hOut = INVALID_HANDLE_VALUE;
        if (!writeOk) goto done;
        if (e.attributes != 0) SetFileAttributesW(longTarget.c_str(), e.attributes & kAttrMask);
        ctx->filesDone.fetch_add(1, std::memory_order_relaxed);
    }

    // Write the ready marker into the temp folder, then atomically rename it.
    {
        std::string marker = WideToUtf8(b.shaHex) + "\n" + WideToUtf8(b.appName) + "\n" +
                             WideToUtf8(b.mainExe) + "\n";
        if (!WriteFileSimple(ctx->partialDir + L"\\.ready", marker)) {
            err = std::wstring(L(L"无法写入缓存标记：", L"Cannot write cache marker: ")) + WinErr(GetLastError());
            goto done;
        }
    }
    if (!MoveFileExW(ctx->partialDir.c_str(), ctx->cacheDir.c_str(), MOVEFILE_WRITE_THROUGH)) {
        DWORD firstErr = GetLastError();
        if (firstErr == ERROR_ALREADY_EXISTS || firstErr == ERROR_FILE_EXISTS ||
            firstErr == ERROR_DIR_NOT_EMPTY || firstErr == ERROR_ACCESS_DENIED) {
            DeleteTree(ctx->cacheDir);
            if (!MoveFileExW(ctx->partialDir.c_str(), ctx->cacheDir.c_str(), MOVEFILE_WRITE_THROUGH)) {
                err = std::wstring(L(L"无法完成缓存目录准备：", L"Cannot finalize cache directory: ")) + WinErr(GetLastError());
                goto done;
            }
        } else {
            err = std::wstring(L(L"无法完成缓存目录准备：", L"Cannot finalize cache directory: ")) + WinErr(firstErr);
            goto done;
        }
    }
    ok = true;

done:
    if (hExe != INVALID_HANDLE_VALUE) CloseHandle(hExe);
    if (!ok) DeleteTree(ctx->partialDir);
    return ok;
}

static DWORD WINAPI WorkerThunk(LPVOID param) {
    ExtractContext* ctx = (ExtractContext*)param;
    std::wstring err;
    bool ok = false;
    try {
        ok = ExtractToCache(ctx, err);
    } catch (const std::bad_alloc&) {
        err = L(L"内存不足，无法准备应用。", L"Not enough memory to prepare the application.");
        ok = false;
    } catch (...) {
        err = L(L"准备应用时发生未知错误。", L"An unexpected error occurred while preparing the application.");
        ok = false;
    }
    if (!ok) {
        DeleteTree(ctx->partialDir);
        ctx->error = err;
        ctx->failed.store(true, std::memory_order_release);
    }
    ctx->done.store(true, std::memory_order_release);
    return 0;
}

// ---------------------------------------------------------------------------
// First-run progress window (GDI+, WinUI-inspired light/dark card)
// ---------------------------------------------------------------------------
static Gdiplus::Bitmap* g_splashIcon = nullptr;

static Gdiplus::Bitmap* GetSplashIcon() {
    if (g_splashIcon) return g_splashIcon;
    HICON hi = (HICON)LoadImageW(g_hInstance, MAKEINTRESOURCEW(1), IMAGE_ICON, 64, 64, LR_DEFAULTCOLOR);
    if (!hi) return nullptr;
    Gdiplus::Bitmap* bmp = Gdiplus::Bitmap::FromHICON(hi);
    DestroyIcon(hi);
    if (bmp && bmp->GetLastStatus() == Gdiplus::Ok) {
        g_splashIcon = bmp;
        return g_splashIcon;
    }
    delete bmp;
    return nullptr;
}

static void FillRoundedRect(Gdiplus::Graphics& g, Gdiplus::Brush& brush, const Gdiplus::RectF& r, float radius) {
    using namespace Gdiplus;
    GraphicsPath path;
    float d = radius * 2.0f;
    if (d > r.Width) d = r.Width;
    if (d > r.Height) d = r.Height;
    float rad = d / 2.0f;
    path.AddArc(r.X, r.Y, d, d, 180, 90);
    path.AddArc(r.X + r.Width - d, r.Y, d, d, 270, 90);
    path.AddArc(r.X + r.Width - d, r.Y + r.Height - d, d, d, 0, 90);
    path.AddArc(r.X, r.Y + r.Height - d, d, d, 90, 90);
    path.CloseFigure();
    g.FillPath(&brush, &path);
}

static void PaintSplash(HWND hwnd) {
    using namespace Gdiplus;
    PAINTSTRUCT ps;
    HDC hdc = BeginPaint(hwnd, &ps);
    RECT rc;
    GetClientRect(hwnd, &rc);
    int W = rc.right, H = rc.bottom;
    if (W <= 0 || H <= 0) {
        EndPaint(hwnd, &ps);
        return;
    }
    HDC memDC = CreateCompatibleDC(hdc);
    HBITMAP bmp = CreateCompatibleBitmap(hdc, W, H);
    HGDIOBJ oldBmp = SelectObject(memDC, bmp);

    ExtractContext* ctx = g_ctx;
    {
        Graphics g(memDC);
        g.SetSmoothingMode(SmoothingModeAntiAlias);
        g.SetInterpolationMode(InterpolationModeHighQualityBicubic);
        g.SetPixelOffsetMode(PixelOffsetModeHighQuality);
        g.SetTextRenderingHint(TextRenderingHintAntiAliasGridFit);
        float scale = (float)W / 480.0f;
        g.ScaleTransform(scale, scale);

        const bool dark = g_darkTheme;
        Color bg = dark ? Color(32, 32, 32) : Color(250, 250, 250);
        Color primary = dark ? Color(255, 255, 255) : Color(27, 27, 27);
        Color secondary = dark ? Color(198, 198, 198) : Color(92, 92, 92);
        Color tertiary = dark ? Color(152, 152, 152) : Color(116, 116, 116);
        Color accent = dark ? Color(96, 165, 250) : Color(0, 103, 192);
        Color track = dark ? Color(58, 58, 58) : Color(229, 229, 229);

        SolidBrush bgBrush(bg);
        g.FillRectangle(&bgBrush, 0.0f, 0.0f, 480.0f, 188.0f);
        Pen borderPen(dark ? Color(36, 255, 255, 255) : Color(24, 0, 0, 0), 1.0f);
        g.DrawRectangle(&borderPen, 0.5f, 0.5f, 479.0f, 187.0f);

        SolidBrush primaryBrush(primary), secondaryBrush(secondary), tertiaryBrush(tertiary),
            accentBrush(accent), trackBrush(track);

        Bitmap* icon = GetSplashIcon();
        if (icon) {
            g.DrawImage(icon, RectF(28, 24, 40, 40));
        } else {
            FillRoundedRect(g, accentBrush, RectF(28, 24, 40, 40), 10.0f);
        }

        const wchar_t* famName = SplashFontFamily();
        FontFamily family(famName);
        FontFamily fallback(L"Segoe UI");
        FontFamily* fam = family.GetLastStatus() == Ok ? &family : &fallback;
        if (fam == &fallback) famName = L"Segoe UI";

        Font titleFont(fam, 16.0f, FontStyleBold, UnitPixel);
        Font subFont(fam, 12.2f, FontStyleRegular, UnitPixel);
        Font statusFont(fam, 12.0f, FontStyleRegular, UnitPixel);
        Font pctFont(fam, 12.0f, FontStyleBold, UnitPixel);
        Font hintFont(fam, 11.2f, FontStyleRegular, UnitPixel);

        StringFormat sf;
        sf.SetTrimming(StringTrimmingEllipsisCharacter);
        sf.SetFormatFlags(StringFormatFlagsNoWrap);

        const std::wstring& name = ctx->bundle->appName;
        g.DrawString(name.c_str(), (INT)name.size(), &titleFont, RectF(80, 20, 372, 26), &sf, &primaryBrush);
        std::wstring sub = L(L"NestPack · 首次启动，正在准备应用", L"NestPack · First-run setup");
        g.DrawString(sub.c_str(), (INT)sub.size(), &subFont, RectF(80, 46, 372, 20), &sf, &secondaryBrush);

        uint64_t total = ctx->bundle->totalSize;
        uint64_t doneBytes = ctx->processedBytes.load(std::memory_order_relaxed);
        long filesDone = (long)ctx->filesDone.load(std::memory_order_relaxed);
        long filesTotal = (long)ctx->bundle->fileCount;
        if (filesDone > filesTotal) filesDone = filesTotal;
        int pct = total > 0 ? (int)((doneBytes * 100) / total) : 0;
        if (pct < 0) pct = 0;
        if (pct > 100) pct = 100;

        wchar_t buf[128];
        std::wstring status;
        {
            const wchar_t* fmt = L(L"正在释放文件  %ld / %ld", L"Extracting files  %ld / %ld");
            swprintf(buf, 128, fmt, filesDone, filesTotal);
            status = buf;
        }
        g.DrawString(status.c_str(), (INT)status.size(), &statusFont, RectF(28, 92, 330, 20), &sf, &secondaryBrush);

        StringFormat sfRight;
        sfRight.SetAlignment(StringAlignmentFar);
        sfRight.SetFormatFlags(StringFormatFlagsNoWrap);
        swprintf(buf, 128, L"%d%%", pct);
        g.DrawString(buf, (INT)wcslen(buf), &pctFont, RectF(356, 92, 96, 20), &sfRight, &accentBrush);

        FillRoundedRect(g, trackBrush, RectF(28, 122, 424, 6), 3.0f);
        if (pct > 0) {
            float fw = 424.0f * (float)pct / 100.0f;
            if (fw < 6.0f) fw = 6.0f;
            if (fw > 424.0f) fw = 424.0f;
            FillRoundedRect(g, accentBrush, RectF(28, 122, fw, 6), 3.0f);
        }

        std::wstring hint = L(L"准备一次，之后直接打开；无需每次解压",
                              L"Prepared once, then opens directly — no extraction on later launches");
        g.DrawString(hint.c_str(), (INT)hint.size(), &hintFont, RectF(28, 143, 424, 20), &sf, &tertiaryBrush);
    }

    BitBlt(hdc, 0, 0, W, H, memDC, 0, 0, SRCCOPY);
    SelectObject(memDC, oldBmp);
    DeleteObject(bmp);
    DeleteDC(memDC);
    EndPaint(hwnd, &ps);
}

static LRESULT CALLBACK SplashWndProc(HWND hwnd, UINT msg, WPARAM wp, LPARAM lp) {
    switch (msg) {
        case WM_TIMER:
            InvalidateRect(hwnd, nullptr, FALSE);
            return 0;
        case WM_ERASEBKGND:
            return 1;
        case WM_PAINT:
            PaintSplash(hwnd);
            return 0;
        case WM_DESTROY:
            KillTimer(hwnd, 1);
            return 0;
        default:
            return DefWindowProcW(hwnd, msg, wp, lp);
    }
}

static bool ShowSplashWindow(ExtractContext* ctx) {
    static bool registered = false;
    if (!registered) {
        WNDCLASSEXW wc = {};
        wc.cbSize = sizeof(wc);
        wc.style = CS_DROPSHADOW;
        wc.lpfnWndProc = SplashWndProc;
        wc.hInstance = g_hInstance;
        wc.hCursor = LoadCursorW(nullptr, IDC_ARROW);
        wc.hIcon = LoadIconW(g_hInstance, MAKEINTRESOURCEW(1));
        wc.lpszClassName = L"NestPack.SplashWindow";
        if (!RegisterClassExW(&wc)) return false;
        registered = true;
    }
    int dpi = 96;
    HMODULE user32 = GetModuleHandleW(L"user32.dll");
    if (user32) {
        typedef UINT(WINAPI * GetDpiForSystemFn)();
        auto fn = (GetDpiForSystemFn)GetProcAddress(user32, "GetDpiForSystem");
        if (fn) dpi = (int)fn();
    }
    if (dpi < 96) dpi = 96;
    int w = MulDiv(480, dpi, 96);
    int h = MulDiv(188, dpi, 96);
    RECT wa = {0, 0, 0, 0};
    SystemParametersInfoW(SPI_GETWORKAREA, 0, &wa, 0);
    int x = wa.left + ((wa.right - wa.left) - w) / 2;
    int y = wa.top + ((wa.bottom - wa.top) - h) / 2;

    HWND hwnd = CreateWindowExW(WS_EX_TOOLWINDOW, L"NestPack.SplashWindow", L"NestPack", WS_POPUP, x, y, w, h,
                                nullptr, nullptr, g_hInstance, nullptr);
    if (!hwnd) return false;
    ctx->hwnd = hwnd;
    BOOL dark = g_darkTheme ? TRUE : FALSE;
    DwmSetWindowAttribute(hwnd, 20, &dark, sizeof(dark)); // DWMWA_USE_IMMERSIVE_DARK_MODE
    DWORD corner = 2;                                     // DWMWCP_ROUND
    DwmSetWindowAttribute(hwnd, 33, &corner, sizeof(corner));
    DWORD borderNone = 0xFFFFFFFE;                        // DWMWA_COLOR_NONE
    DwmSetWindowAttribute(hwnd, 34, &borderNone, sizeof(borderNone));
    SetTimer(hwnd, 1, 33, nullptr);
    ShowWindow(hwnd, SW_SHOWNOACTIVATE);
    UpdateWindow(hwnd);
    return true;
}

static void DestroySplashWindow(ExtractContext* ctx) {
    if (ctx->hwnd) {
        DestroyWindow(ctx->hwnd);
        ctx->hwnd = nullptr;
    }
    MSG msg;
    while (PeekMessageW(&msg, nullptr, 0, 0, PM_REMOVE)) {
        if (msg.message == WM_QUIT) continue;
        TranslateMessage(&msg);
        DispatchMessageW(&msg);
    }
}

// ---------------------------------------------------------------------------
// Process launch
// ---------------------------------------------------------------------------
static std::wstring GetArgsAfterExe() {
    const wchar_t* p = GetCommandLineW();
    if (!p) return L"";
    while (*p == L' ' || *p == L'\t') ++p;
    if (*p == L'"') {
        ++p;
        while (*p && *p != L'"') ++p;
        if (*p == L'"') ++p;
    } else {
        while (*p && *p != L' ' && *p != L'\t') ++p;
    }
    return std::wstring(p);
}

static bool LaunchApp(const std::wstring& cacheDir, const BundleInfo& b, std::wstring& err) {
    std::wstring exe = cacheDir + L"\\" + b.mainExe;
    DWORD attr = GetFileAttributesW(LongPath(exe).c_str());
    if (attr == INVALID_FILE_ATTRIBUTES || (attr & FILE_ATTRIBUTE_DIRECTORY)) {
        err = std::wstring(L(L"找不到主程序：", L"Main executable not found: ")) + exe;
        return false;
    }
    std::wstring workDir;
    if (b.options & 1) {
        workDir = cacheDir;
    } else {
        size_t slash = exe.find_last_of(L'\\');
        workDir = slash == std::wstring::npos ? cacheDir : exe.substr(0, slash);
    }
    std::wstring args = GetArgsAfterExe();
    std::wstring cmd = L"\"" + exe + L"\"" + args;
    std::vector<wchar_t> cmdBuf(cmd.begin(), cmd.end());
    cmdBuf.push_back(L'\0');
    STARTUPINFOW si = {};
    si.cb = sizeof(si);
    PROCESS_INFORMATION pi = {};
    if (!CreateProcessW(exe.c_str(), cmdBuf.data(), nullptr, nullptr, FALSE, 0, nullptr, workDir.c_str(), &si, &pi)) {
        DWORD code = GetLastError();
        err = std::wstring(L(L"无法启动主程序：", L"Failed to launch the main executable: ")) + WinErr(code) +
              L"\n\n" + exe;
        return false;
    }
    CloseHandle(pi.hThread);
    CloseHandle(pi.hProcess);
    return true;
}

static void ShowErrorBox(const std::wstring& title, const std::wstring& text) {
    MessageBoxW(nullptr, text.c_str(), title.empty() ? L"NestPack" : title.c_str(),
                MB_OK | MB_ICONERROR | MB_SETFOREGROUND);
}

// ---------------------------------------------------------------------------
// Entry point
// ---------------------------------------------------------------------------
int WINAPI wWinMain(HINSTANCE hInstance, HINSTANCE, PWSTR, int) {
    g_hInstance = hInstance;
    g_lang = ResolveLangId();
    g_zh = (g_lang == 1);
    g_darkTheme = ReadDarkTheme();

    Gdiplus::GdiplusStartupInput gdiInput;
    ULONG_PTR gdiToken = 0;
    Gdiplus::GdiplusStartup(&gdiToken, &gdiInput, nullptr);

    int exitCode = 1;
    std::wstring exePath = GetModulePath();
    BundleInfo bundle;
    std::wstring err;

    do {
        if (exePath.empty()) {
            err = L(L"无法确定当前程序路径。", L"Cannot determine the current executable path.");
            break;
        }
        if (!LoadBundleInfo(exePath, bundle, err)) break;

        std::wstring cacheRoot = GetCacheRoot();
        if (cacheRoot.empty()) {
            err = L(L"无法定位本地缓存目录（LOCALAPPDATA）。", L"Cannot locate the local cache directory (LOCALAPPDATA).");
            break;
        }
        std::wstring cacheDir = cacheRoot + L"\\" + bundle.shaShort;

        // Fast path: already prepared by an earlier launch.
        if (IsCacheReady(cacheDir, bundle.shaHex, bundle.mainExe)) {
            if (LaunchApp(cacheDir, bundle, err)) exitCode = 0;
            break;
        }

        if (!EnsureDirTree(cacheRoot)) {
            err = std::wstring(L(L"无法创建缓存目录：", L"Cannot create the cache directory: ")) + WinErr(GetLastError());
            break;
        }

        // Serialize extraction across concurrently launched copies.
        std::wstring mutexName = L"Local\\NestPack.Cache." + bundle.shaShort;
        HANDLE hMutex = CreateMutexW(nullptr, FALSE, mutexName.c_str());
        if (!hMutex) {
            err = std::wstring(L(L"无法创建同步锁：", L"Cannot create synchronization mutex: ")) + WinErr(GetLastError());
            break;
        }
        DWORD mw = WaitForSingleObject(hMutex, 15 * 60 * 1000);
        if (mw != WAIT_OBJECT_0 && mw != WAIT_ABANDONED) {
            CloseHandle(hMutex);
            err = L(L"等待另一个正在准备应用的实例超时。", L"Timed out waiting for another instance that is preparing the app.");
            break;
        }

        // Another instance may have finished while we waited.
        if (IsCacheReady(cacheDir, bundle.shaHex, bundle.mainExe)) {
            ReleaseMutex(hMutex);
            CloseHandle(hMutex);
            if (LaunchApp(cacheDir, bundle, err)) exitCode = 0;
            break;
        }

        ExtractContext ctx;
        ctx.exePath = exePath;
        ctx.cacheDir = cacheDir;
        ctx.partialDir = cacheDir + L".tmp-" + NumStr(GetCurrentProcessId()) + L"-" + NumStr(GetTickCount64());
        ctx.bundle = &bundle;

        DWORD tid = 0;
        ctx.hThread = CreateThread(nullptr, 0, WorkerThunk, &ctx, 0, &tid);
        if (!ctx.hThread) {
            DWORD code = GetLastError();
            ReleaseMutex(hMutex);
            CloseHandle(hMutex);
            err = std::wstring(L(L"无法启动准备工作线程：", L"Cannot start the preparation worker: ")) + WinErr(code);
            break;
        }

        g_ctx = &ctx;
        DWORD startTick = GetTickCount();
        bool windowShown = false;
        for (;;) {
            DWORD wr = WaitForSingleObject(ctx.hThread, 25);
            if (windowShown) {
                MSG msg;
                while (PeekMessageW(&msg, nullptr, 0, 0, PM_REMOVE)) {
                    if (msg.message == WM_QUIT) continue;
                    TranslateMessage(&msg);
                    DispatchMessageW(&msg);
                }
            }
            if (wr == WAIT_OBJECT_0) break;
            if (!windowShown && GetTickCount() - startTick >= 320) {
                windowShown = ShowSplashWindow(&ctx);
            }
        }
        if (windowShown) DestroySplashWindow(&ctx);
        WaitForSingleObject(ctx.hThread, INFINITE);
        CloseHandle(ctx.hThread);
        g_ctx = nullptr;
        ReleaseMutex(hMutex);
        CloseHandle(hMutex);

        if (ctx.failed.load(std::memory_order_acquire)) {
            err = ctx.error.empty() ? L(L"准备应用失败。", L"Failed to prepare the application.") : ctx.error;
            break;
        }
        if (LaunchApp(cacheDir, bundle, err)) exitCode = 0;
    } while (false);

    if (exitCode != 0) {
        if (err.empty()) err = L(L"启动失败。", L"Launch failed.");
        ShowErrorBox(bundle.appName.empty() ? std::wstring(L"NestPack") : bundle.appName, err);
    }

    delete g_splashIcon;
    g_splashIcon = nullptr;
    Gdiplus::GdiplusShutdown(gdiToken);
    return exitCode;
}
