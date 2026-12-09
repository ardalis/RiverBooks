using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("RiverBooks.EmailSending.Tests")]
// for NSubstitute substitutes of internal interfaces (ISendEmail)
[assembly: InternalsVisibleTo("DynamicProxyGenAssembly2")]
namespace RiverBooks.EmailSending;

internal class AssemblyInfo { }
