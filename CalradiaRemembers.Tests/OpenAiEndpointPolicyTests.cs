// Code written by Gabriel Mailhot, 17/08/2026.
// Player request: run two local servers (one model each) and point different roles at different endpoints. This
// policy decides which OpenAI-Compatible endpoint a role calls: its own override, or the shared one. If it drifted,
// a role would silently hit the wrong server (or none), so these pin the fallback and the whitespace/trim handling
// the live client resolution relies on.

#region

using CalradiaRemembers.Logic.Providers;
using FluentAssertions;
using NUnit.Framework;

#endregion

namespace CalradiaRemembers.Tests
{
    [TestFixture]
    public sealed class OpenAiEndpointPolicyTests
    {
        // The whole point of the feature: a role with its own endpoint calls THAT server, not the shared one, so
        // two roles can be split across two machines.
        [Test]
        public void GIVEN_a_role_override_WHEN_resolving_THEN_the_override_wins()
        {
            OpenAiEndpointPolicy.Resolve("http://pc1:1234/v1", "http://pc2:1234/v1")
                .Should().Be("http://pc2:1234/v1");
        }

        // The default that keeps every existing setup working: a role with no override inherits the shared endpoint,
        // so a player who never touches the new fields sees exactly the old single-endpoint behaviour.
        [Test]
        public void GIVEN_no_role_override_WHEN_resolving_THEN_the_shared_endpoint_is_used()
        {
            OpenAiEndpointPolicy.Resolve("http://pc1:1234/v1", "").Should().Be("http://pc1:1234/v1");
            OpenAiEndpointPolicy.Resolve("http://pc1:1234/v1", "   ").Should().Be("http://pc1:1234/v1");
            OpenAiEndpointPolicy.Resolve("http://pc1:1234/v1", null).Should().Be("http://pc1:1234/v1");
        }

        // A stray space around a pasted URL must never corrupt the call, whichever side it comes from.
        [Test]
        public void GIVEN_surrounding_whitespace_WHEN_resolving_THEN_the_result_is_trimmed()
        {
            OpenAiEndpointPolicy.Resolve("  http://pc1:1234/v1  ", null).Should().Be("http://pc1:1234/v1");
            OpenAiEndpointPolicy.Resolve("http://pc1:1234/v1", "  http://pc2:1234/v1  ").Should().Be("http://pc2:1234/v1");
        }

        // Nothing configured at all resolves to empty (never null), so callers can test IsNullOrWhiteSpace uniformly.
        [Test]
        public void GIVEN_nothing_configured_WHEN_resolving_THEN_it_is_empty()
        {
            OpenAiEndpointPolicy.Resolve(null, null).Should().BeEmpty();
        }

        // LICH.ab (Discord 03/12/2026): LM Studio set as http://127.0.0.1:1234, no /v1. The client adds only
        // /chat/completions, LM Studio answered HTTP 200 with an error body in 57 ms, and every chat failed.
        [TestCase("http://127.0.0.1:1234", "http://127.0.0.1:1234/v1")]
        [TestCase("http://localhost:1234/", "http://localhost:1234/v1")]
        [TestCase("  http://localhost:11434  ", "http://localhost:11434/v1")]
        [TestCase("https://my-server.example", "https://my-server.example/v1")]
        public void GIVEN_an_address_with_no_path_WHEN_resolving_THEN_v1_is_added(string written, string expected)
        {
            OpenAiEndpointPolicy.Resolve(written, null).Should().Be(expected);
            OpenAiEndpointPolicy.Resolve("http://pc1:1234/v1", written).Should().Be(expected);
        }

        // An address with a path of its own is the player's (a proxy, a gateway): never touched.
        [TestCase("http://localhost:1234/v1")]
        [TestCase("http://localhost:1234/v1/")]
        [TestCase("http://gateway:8080/openai/v1")]
        [TestCase("http://localhost:1234/api")]
        [TestCase("http://localhost:1234/?key=x")]
        [TestCase("localhost:1234")]
        [TestCase("not a url")]
        public void GIVEN_an_address_with_a_path_or_not_an_http_address_WHEN_resolving_THEN_it_is_kept(string written)
        {
            OpenAiEndpointPolicy.WithApiPath(written).Should().Be(written);
        }
    }
}
