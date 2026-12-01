// Code written by Gabriel Mailhot, 30/11/2026.
// Gabriel, 30/11/2026: "corrige la contradiction et fige la scène". The group PROSE bench (docs/benchmarks/group-prose) ranks models
// on one scene, the ransom table; a model added later is comparable only if it plays the very same sheets. This test holds the
// scene's fingerprint, so an edit to the sheets, memories, secrets, traits or opening line fails here instead of silently
// changing what the bench measures.

#region

using System;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using NUnit.Framework;

#endregion

namespace CalradiaRemembers.Tests.Conversation
{
   [TestFixture]
   public sealed class RansomTableFrozenTests
   {
      private const string FrozenFingerprint = "37ACB61D9E336985AA26081B65A8A0096F827309AC18B7EC08CA946EEC720401";

      [Test]
      public void GIVEN_the_ransom_table_of_the_prose_bench_WHEN_its_sheets_are_fingerprinted_THEN_they_match_the_frozen_version()
      {
         MethodInfo build = typeof(GroupConversationSimulation).GetMethod("RansomTable", BindingFlags.NonPublic | BindingFlags.Static)!;
         object scene = build.Invoke(null, null)!;
         string json = JsonSerializer.Serialize(scene, scene.GetType(), new JsonSerializerOptions {IncludeFields = true});
         string fingerprint = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(json)));

         Assert.That(fingerprint, Is.EqualTo(FrozenFingerprint),
            $"The ransom table (v{GroupConversationSimulation.RansomTableVersion}) is FROZEN: the PROSE bench compares models on this exact scene. "
            + "If the change is meant, bump RansomTableVersion, set FrozenFingerprint to the value above, note the version in "
            + "docs/benchmarks/group-prose/README.md, and re-run the models a new one will be compared with.");
      }
   }
}
