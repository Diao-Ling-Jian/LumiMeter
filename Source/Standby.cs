using System;
using System.Linq;

namespace LumiMeter {
internal sealed class HostStarts {
 int[] previous=new int[0];
 internal bool Update(int[] ids){
  bool start=ids.Any(id=>id!=0&&!previous.Contains(id));
  previous=ids;
  return start;
 }
}
}
