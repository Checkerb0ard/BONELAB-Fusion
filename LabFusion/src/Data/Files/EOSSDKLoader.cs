using System.Runtime.InteropServices;
using LabFusion.Utilities;
using NativeLibrary = MelonLoader.NativeLibrary;

namespace LabFusion.Data;

public static class EOSSDKLoader
{
    public static bool IsSDKLoaded { get; private set; } = false;
    
    internal static IntPtr LibraryPtr { get; private set; } = IntPtr.Zero;

    public static void OnLoadEOSSDK()
    {
        // If it's already loaded, don't load it again
        if (IsSDKLoaded)
        {
            return;
        }
        
        // Extracts EOSSDK and loads it into the game
        string sdkPath = PersistentData.GetPath(PlatformHelper.IsAndroid ? "libEOSSDK.so" : "EOSSDK-Win64-Shipping.dll");
        
        ExtractSDK(sdkPath, false);
        
        if (TryLoadSDK(sdkPath, out var libraryPtr, out var errorCode))
        {
            OnLoadSDK(libraryPtr);
        }
        // 193 is a corrupted file
        else if (errorCode == 193)
        {
            FusionLogger.Error("EOSSDK was corrupted, attempting re-extraction...");
            
            ExtractSDK(sdkPath, true);
            
            if (TryLoadSDK(sdkPath, out libraryPtr, out _))
            {
                OnLoadSDK(libraryPtr);
            }
        }
    }

    private static void ExtractSDK(string path, bool overwrite = false)
    {
        string resourcePath = PlatformHelper.IsAndroid ? ResourcePaths.EOSSDKPathAndroid : ResourcePaths.EOSSDKPathWindows;
        
        if (!File.Exists(path) || overwrite)
        {
            File.WriteAllBytes(path, EmbeddedResource.LoadBytesFromAssembly(FusionMod.FusionAssembly, resourcePath));
        }
        else
        {
            FusionLogger.Log("EOSSDK already exists, skipping extraction.");
        }
    }

    private static bool TryLoadSDK(string path, out IntPtr libraryPtr, out uint errorCode)
    {
        errorCode = 0;

        libraryPtr = NativeLibrary.LoadLib(path);
        
        if (libraryPtr != IntPtr.Zero)
        {
            return true;
        }
        
        if (PlatformHelper.IsAndroid)
        {
            errorCode = (uint)dlerror();
        }
        else
        {
            errorCode = DllTools.GetLastError();
        }

        return false;
    }

    private static void OnLoadSDK(IntPtr libraryPtr)
    {
        LibraryPtr = libraryPtr;

        FusionLogger.Log("Successfully loaded the EOSSDK into the application!");
        IsSDKLoaded = true;
    }
    
    [DllImport("libdl.so")]
    private static extern IntPtr dlerror();
}