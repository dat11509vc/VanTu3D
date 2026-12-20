using System;
using System.IO;
using UnityEngine;
using VanTu.MP1;

public static class MP1CharacterProfileValidation
{
    public static void Run()
    {
        string path = Environment.GetEnvironmentVariable("VT_MP1_PROFILE_TEST_PATH");
        if (string.IsNullOrEmpty(path) || File.Exists(path) || File.Exists(path + ".tmp"))
            throw new InvalidOperationException("A fresh validation path is required.");

        try
        {
            var store = new CharacterProfileStore(path);
            Require(store.Load(out _) == CharacterProfileStatus.Missing, "new install");
            Require(CharacterProfile.TryCreate("  Nguye\u0302\u0303n An  ", CharacterProfile.Female,
                "tied-long", "lay-blue", out var female), "decomposed Vietnamese");
            Require(female.DisplayName == "Nguyễn An", "name normalization");
            Require(CharacterProfile.TryCreate("安明", CharacterProfile.Male, "short", "linen",
                out var male), "Chinese name");
            foreach (string invalid in new[] { "", "123", "<An>", "An\nMai", "An\u202EMai",
                "\u0301An", "An--Mai", new string('A', 25), "\uD800" })
            {
                Require(!CharacterProfile.TryCreate(invalid, CharacterProfile.Male, "short",
                    "linen", out _), "reject invalid name");
            }
            Require(!CharacterProfile.TryCreate("An", "other", "short", "linen", out _),
                "reject invalid body");
            Require(!CharacterProfile.TryCreate("An", CharacterProfile.Male, "../short", "linen",
                out _), "reject invalid option id");

            Require(store.LoadOrCreate(female, out _) == CharacterProfileStatus.Ready, "save");
            var reopened = new CharacterProfileStore(path);
            Require(reopened.Load(out var loaded) == CharacterProfileStatus.Ready &&
                loaded.DisplayName == female.DisplayName && loaded.BodyId == female.BodyId &&
                loaded.HairId == female.HairId && loaded.OutfitId == female.OutfitId &&
                loaded.Version == 1, "reopen profile");
            Require(reopened.LoadOrCreate(male, out var kept) == CharacterProfileStatus.Ready &&
                kept.DisplayName == female.DisplayName, "repeat creation keeps existing profile");

            const string future = "{\"version\":99,\"payload\":true}";
            File.WriteAllText(path, future);
            Require(reopened.Load(out _) == CharacterProfileStatus.UnsupportedVersion &&
                reopened.LoadOrCreate(male, out _) == CharacterProfileStatus.UnsupportedVersion &&
                File.ReadAllText(path) == future, "preserve unsupported schema");

            File.WriteAllText(path, "{\"version\":1,\"displayName\":");
            Require(reopened.Load(out _) == CharacterProfileStatus.Invalid, "truncated profile");
            Require(reopened.LoadOrCreate(male, out _) == CharacterProfileStatus.Ready &&
                reopened.Load(out loaded) == CharacterProfileStatus.Ready &&
                loaded.DisplayName == male.DisplayName && !File.Exists(path + ".tmp"),
                "repair and reopen corrupt profile");
            File.WriteAllBytes(path, new byte[] { 0xff, 0xff });
            Require(reopened.Load(out _) == CharacterProfileStatus.Invalid, "invalid UTF-8");
            File.WriteAllText(path, new string('x', 4097));
            Require(reopened.Load(out _) == CharacterProfileStatus.Invalid, "oversized profile");

            Debug.Log("MP1 profile validation passed: Unicode, persistence, corruption, schema and size.");
        }
        finally
        {
            File.Delete(path);
        }
    }

    private static void Require(bool condition, string check)
    {
        if (!condition)
            throw new InvalidOperationException("MP1 profile validation failed: " + check);
    }
}
