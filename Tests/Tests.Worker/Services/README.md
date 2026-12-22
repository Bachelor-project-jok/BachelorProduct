# FakedllService tests


Tests use Moq to replace `IFakedllNative`, not the real DLL. [Helpers.cs](Helpers.cs) shares the native record layouts; test helpers allocate and free unmanaged memory.


## GetAllCars()


**Blackbox:** Mapping 0, 1, and 3 cars; empty/max-length strings; zero values; consistent repeated results; null data and missing DLL errors.


**Whitebox:** Early exits skip the count call; every invocation queries native data; pointer stepping maps two records; negative counts throw; count errors propagate unchanged.


## GetAllUsers()


**Blackbox:** Mapping three users; empty/max-length strings; zero ID; consistent repeated results; null data and missing DLL errors.


**Whitebox:** Null-pointer guard, unchanged native exceptions, pointer stepping across three records, and native call counts on single/repeated calls.


The service always reads three users, so zero/one-user and negative-count cases do not apply.


## Login()


**Blackbox:** Input validation, whitespace preservation, successful/failed authentication, returned user ID, and null/non-null ANSI email pointers.


**Whitebox:** Invalid inputs never reach native code; valid credentials pass through unchanged exactly once; repeated calls are not cached; native exceptions propagate unchanged.




# GrpcWorkerService tests


Tests mock `IFakedllService` and use in-memory configuration; no gRPC server or native DLL is started.


## GetCars()/GetUsers()


**Blackbox:** Empty, single, and multiple records with every reply field checked.


**Whitebox:** Each invocation calls only the matching dependency once, including repeated calls. Dependency errors propagate unchanged without retries.


## Login()


**Blackbox:** Null request, credential validation mapped to `InvalidArgument`, successful/failed authentication replies, and unrelated failures propagated unchanged.


**Whitebox:** Null requests skip the dependency; credentials pass through unchanged once per call, without caching or retries. Only credential argument errors are translated; unrelated argument errors and missing-DLL errors propagate.


## BenchmarkEcho()


**Blackbox:** Enabled returns the expected three benchmark cars with every field checked. Disabled or missing configuration returns `StatusCode.Unimplemented`.


**Whitebox:** Never calls `IFakedllService`, whether enabled, disabled, or unconfigured.


The black-box tests treat configuration-controlled availability and the fixed benchmark reply as the public contract. They check observable replies/statuses, not whether the implementation uses an `if` statement or how it calls dependencies.

