Networking lands in milestone M4: Netcode for GameObjects, Facepunch Steam transport, host authority.

Solo nights run without a network session. Host and join use NGO. Steam relay is used when a Steam lobby is ready; otherwise Unity Transport carries the same lobby code on the local machine. Tests use the offline path and do not need Steam.

The design doc’s 4-client test with 150 ms latency and 2% loss needs two or more PCs and real Steam accounts.
