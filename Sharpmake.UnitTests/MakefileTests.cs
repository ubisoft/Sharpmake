// Copyright (c) Ubisoft. All Rights Reserved.
// Licensed under the Apache 2.0 License. See LICENSE.md in the project root for license information.

using System.Collections.Generic;
using NUnit.Framework;
using Sharpmake.Generators.Generic;

namespace Sharpmake.UnitTests
{
    [TestFixture]
    public class MakefileTests
    {
        [TestCase("ExampleLib", "libExampleLib.a")]
        [TestCase("libExampleLib.a", "libExampleLib.a")]
        [TestCase("libExampleLib.so", "libExampleLib.so")]
        [TestCase("ExampleLib_Release.lib", "ExampleLib_Release.lib")]
        [TestCase("ExampleLib_Release.LIB", "ExampleLib_Release.LIB")]
        [TestCase(@"dir\ExampleLib.lib", "dir/ExampleLib.lib")]
        public void FixupLibraryNames_HandlesKnownExtensions(string input, string expected)
        {
            var paths = new List<string> { input };

            Makefile.FixupLibraryNames(paths);

            Assert.That(paths, Is.EqualTo(new[] { expected }));
        }
    }
}
