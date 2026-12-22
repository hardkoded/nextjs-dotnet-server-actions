# @hardkoded/nextjs-dotnet-server-actions

The Next.js runtime of [NextDotnet.ServerActions](https://github.com/hardkoded/nextjs-dotnet-server-actions):
Server Actions written in C#.

The .NET library generates typed `'use server'` functions from your `[ServerAction]` methods. Those
functions import `callAction` from this package, which forwards the call to your ASP.NET Core
backend and applies what the method asked for: revalidation, refresh, redirect and cookies.

```bash
npm install @hardkoded/nextjs-dotnet-server-actions
```

| Variable | |
| --- | --- |
| `DOTNET_ACTIONS_URL` | Origin of the backend. Default `http://localhost:5000`. |
| `DOTNET_ACTIONS_SECRET` | The secret shared with the backend. Required outside Development. |

Keep this package and the `NextDotnet.ServerActions` NuGet package on the same version.

See the [repository](https://github.com/hardkoded/nextjs-dotnet-server-actions) for the full guide.
