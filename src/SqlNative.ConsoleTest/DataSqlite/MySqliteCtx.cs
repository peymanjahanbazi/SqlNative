using SqlNative;

namespace SqlNative.ConsoleTest.DataSqlite
{
    public partial class MySqliteCtx : SqliteContext
    {
        private EmpRepository? _Emp;

        public EmpRepository Emp => _Emp ??= new(this);

    }
}
