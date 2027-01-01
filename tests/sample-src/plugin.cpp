#include <windows.h>

extern "C" __declspec(dllexport) const char* GetPluginMessage() {
    return "Plugin loaded: Hello from plugin.dll!";
}
