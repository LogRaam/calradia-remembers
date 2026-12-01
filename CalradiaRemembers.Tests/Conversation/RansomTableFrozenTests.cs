// Code written by Gabriel Mailhot, 30/11/2026.
// Gabriel, 30/11/2026: "corrige la contradiction et fige la scène". The group PROSE bench (docs/benchmarks/group-prose) ranks models
// on fixed scenes, the ransom table and the manor supper; a model added later is comparable only if it plays the very same sheets.
// This test holds each scene's fingerprint, so an edit to the sheets, memories, secrets, traits, opening line or the bench's
// fixed player fails here instead of silently changing what the bench measures.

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
      [TestCase("RansomTable", "839D1FE84BE688A531F9D7E3936AC8D3D75F48BCBAAA8637F5D9393DB0D641EE")]
      [TestCase("ManorSupper", "5FDD9E2578F5187D2AEA55C62E3083970B852FB5281590FE2FF600CDB2C315B5")]
      public void GIVEN_a_prose_bench_scene_WHEN_its_sheets_are_fingerprinted_THEN_they_match_the_frozen_version(string builder, string frozenFingerprint)
      {
         MethodInfo build = typeof(GroupConversationSimulation).GetMethod(builder, BindingFlags.NonPublic | BindingFlags.Static)!;
         object scene = build.Invoke(null, null)!;
         string json = JsonSerializer.Serialize(scene, scene.GetType(), new JsonSerializerOptions {IncludeFields = true});
         string fingerprint = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(json)));

         Assert.That(fingerprint, Is.EqualTo(frozenFingerprint),
            $"{builder} is FROZEN (ransom table v{GroupConversationSimulation.RansomTableVersion}, manor supper v{GroupConversationSimulation.ManorSupperVersion}): "
            + "the PROSE bench compares models on this exact scene. If the change is meant, bump the scene's version constant, set its "
            + "fingerprint here to the value above, note the version in docs/benchmarks/group-prose/README.md, and re-run the models a new one "
            + "will be compared with.");
      }
   }
}
