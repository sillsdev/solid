// Copyright (c) 2007-2014 SIL International
// Licensed under the MIT license: opensource.org/licenses/MIT

using System;
using System.Collections.Generic;
using SIL.WritingSystems;

namespace SolidGui
{
    public class AppWritingSystems
    {
        private static IWritingSystemRepository _sWritingSystemsRepository;

        public static IWritingSystemRepository WritingSystems
        {
            get
            {
                return _sWritingSystemsRepository ?? (_sWritingSystemsRepository = GlobalWritingSystemRepository.Initialize());
            }
        }

        /// <summary>
        /// Finds writing systems by id without asking the repository again for one it has already been asked about.
        /// Every Contains(), Get() and TryGet() of the global repository lists and checks every .ldml file in the shared
        /// writing system folder, which takes about half a second when that folder holds a few hundred files,
        /// and Solid looks up the writing system of each marker every time it displays a record.
        /// Another program, or another Solid, can change the shared folder, so Solid clears Lookup whenever it opens a
        /// dictionary. Call Lookup.Clear() also after anything in Solid that can add or change writing systems.
        /// Tests replace Lookup with one that counts the repository's lookups.
        /// </summary>
        public static WritingSystemLookup Lookup { get; set; } =
            new WritingSystemLookup(id => WritingSystems.TryGet(id, out WritingSystemDefinition definition) ? definition : null);
    }

    public class WritingSystemLookup
    {
        private readonly Func<string, WritingSystemDefinition> _find;
        private readonly Dictionary<string, WritingSystemDefinition> _found = new Dictionary<string, WritingSystemDefinition>();

        /// <param name="find">Returns the writing system with the given id, or null if there is none.</param>
        public WritingSystemLookup(Func<string, WritingSystemDefinition> find)
        {
            _find = find;
        }

        /// <returns>The writing system with this id, or null if there is none.</returns>
        public WritingSystemDefinition Find(string id)
        {
            if (!_found.TryGetValue(id, out WritingSystemDefinition definition))
            {
                definition = _find(id);
                _found[id] = definition;
            }
            return definition;
        }

        public void Clear()
        {
            _found.Clear();
        }
    }
}
