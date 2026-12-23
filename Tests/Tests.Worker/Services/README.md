# Worker service tests


## Run all service tests


From the repository root, run all four suites, including their black-box and
white-box sections:


```powershell
dotnet test .\Tests\Tests.Worker\Tests.Worker.csproj --filter "FullyQualifiedName~Tests.Worker.Services."
```


## FakedllService tests


[FakedllServiceTests.cs](FakedllServiceTests.cs) contains both groups of tests and their shared setup.


Unit tests use Moq to replace `IFakedllNative`. They do not construct native car or user records.






### GetAllCars()


**Blackbox:** A zero count returns an empty list; null data and missing DLL errors are surfaced.


**Whitebox:** Early exits skip the count call; every invocation queries native data; negative counts throw; count errors propagate unchanged.


### GetAllUsers()


**Blackbox:** Null data and missing DLL errors are surfaced.


**Whitebox:** Null-pointer guard and unchanged native exceptions, with exactly one native call in each case.


The service always reads three users, so zero/one-user and negative-count cases do not apply.




### Login()


**Blackbox:** Input validation, whitespace preservation, successful/failed authentication, returned user ID, and null/non-null ANSI email pointers.


**Whitebox:** Invalid inputs never reach native code; valid credentials pass through unchanged exactly once; repeated calls are not cached; native exceptions propagate unchanged.




## GrpcWorkerService tests


[GrpcWorkerServiceTests.cs](GrpcWorkerServiceTests.cs) contains both groups of tests and their shared setup.


Tests mock `IFakedllService` and use in-memory configuration; no gRPC server or native DLL is started.






### GetCars()/GetUsers()


**Blackbox:** Empty, single, and multiple records with every reply field checked.


**Whitebox:** Each invocation calls only the matching dependency once, including repeated calls. Dependency errors propagate unchanged without retries.


### Login()


**Blackbox:** Null request, credential validation mapped to `InvalidArgument`, successful/failed authentication replies, and unrelated failures propagated unchanged.


**Whitebox:** Null requests skip the dependency; credentials pass through unchanged once per call, without caching or retries. Only credential argument errors are translated; unrelated argument errors and missing-DLL errors propagate.


### BenchmarkEcho()


**Blackbox:** Enabled returns the expected three benchmark cars with every field checked. Disabled or missing configuration returns `StatusCode.Unimplemented`.


**Whitebox:** Never calls `IFakedllService`, whether enabled, disabled, or unconfigured.


The black-box tests treat configuration-controlled availability and the fixed benchmark reply as the public contract. They check observable replies/statuses, not whether the implementation uses an `if` statement or how it calls dependencies.


## WebSocketWorkerService tests


[WebSocketWorkerTests.cs](WebSocketWorkerTests.cs) contains both groups of tests and their in-memory socket setup.


**Blackbox:** Exercises the public handler with an in-memory WebSocket and a mocked `IFakedllService`. Covers HTTP upgrade rejection, fragmented requests, car and user reply mapping, login outcomes, error replies and close status, and enabled/disabled benchmark echo. No server or native DLL is required.


**Whitebox:** Each valid data request calls only the matching dependency once, and login forwards credentials unchanged. Invalid requests, client close, non-WebSocket requests, and benchmark echo do not call `IFakedllService`.


### WebSocket test setup


Both groups use private helpers in the test class to call `HandleAsync` without starting a server or loading the native DLL.


- `CreateService` injects the test's `IFakedllService` mock and sets the benchmark flag in memory.
- `CreateContext` registers a WebSocket feature that accepts the supplied `ScriptedSocket`. For a non-WebSocket request, use a plain `DefaultHttpContext` instead.
- `ScriptedSocket` treats its string arguments as fragments of one text message, then supplies a client close frame so the handler can exit. With no arguments, it closes without sending a message.


Black-box tests inspect the socket's `SentFrames` and `CloseStatus`. White-box tests use the same setup but verify which calls reached the service mock.




## NamedPipeWorkerService tests
It is debatable if these are unit tests or integration tetst. reasons for calling the unit tests:
A single class is tests, dependencoes are mocked/faked, they are isloated


It is diffecult to unit test this lass because all logic are in functions the test project cant access. we can only acess ExecuteAsync()


reasons for it being integration test. We actually start the worker, tests open actual OS named pipe so they are not only in-memory, htye use background threads(because of StartAsync and StopAsync), each test does many things(A single test exercises JSON parsing, routing, IFakedllService invocation, response mapping, JSON serialization, and pipe framing all at once)


[NamedPipesWorkerServiceTests.cs](NamedPipesWorkerServiceTests.cs) contains both groups of tests and their pipe setup.


**Blackbox:** Checks car and user reply fields, login outcomes, unknown operations, enabled/disabled benchmark echo, and whether the service accepts a new connection after malformed JSON.


**Whitebox:** Checks that car and user requests call only the matching dependency once and that login forwards credentials unchanged. Invalid requests and benchmark echo do not call `IFakedllService`.


### Named-pipe test setup


The private harness gives each test a unique pipe name and starts and stops the service through its public lifecycle. Each request opens a fresh connection, writes a newline-terminated JSON message, and reads one reply using the production `WorkerPipeResponse` contract. Connection, I/O, and shutdown have timeouts to keep failures from hanging the test run.
