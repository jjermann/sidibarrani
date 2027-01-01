using Microsoft.VisualStudio.TestTools.UnitTesting;

// The classes share nothing, and two of them take most of the time.
[assembly: Parallelize(Scope = ExecutionScope.ClassLevel)]
