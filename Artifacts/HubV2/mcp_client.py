import asyncio,json,sys
from mcp import ClientSession
from mcp.client.streamable_http import streamablehttp_client
async def main():
 async with streamablehttp_client('http://127.0.0.1:8080/mcp') as (r,w,_):
  async with ClientSession(r,w) as s:
   await s.initialize()
   if sys.argv[1]=='resource': result=await s.read_resource(sys.argv[2])
   else: result=await s.call_tool(sys.argv[1],json.loads(sys.stdin.read()))
   for c in result.content if hasattr(result,'content') else result.contents:
    if hasattr(c,'text'): print(c.text)
asyncio.run(main())
