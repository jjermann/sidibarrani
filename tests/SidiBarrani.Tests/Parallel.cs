using Microsoft.VisualStudio.TestTools.UnitTesting;

// The tests share nothing: each one has an object of its class for itself. Class by class all would wait for the longest.
[assembly: Parallelize(Scope = ExecutionScope.MethodLevel)]
