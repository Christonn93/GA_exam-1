# Reflection on the Use of AI

## How AI Was Used
AI was used to suggest commands for project setup, directory structure, project references, and package installation.
AI assisted with debugging and code analysis, and provided ideas and tips on how to improve my code.

## AI's Contribution
You can review the chat logs under [docs/ai](./docs/ai/).
AI was also highly valuable in drafting, refining, and structuring the README file.

A concrete example of AI's contribution: The AI suggested a dedicated `IUnitOfWork` abstraction for transactions. I evaluated it and decided to remove it, 
as it introduced unnecessary complexity for a single use case. Instead, I moved the transaction logic into `RegistrationRepository.TryAddActiveAsync`,
which is easier to explain and aligns better with the rest of the architecture.

The AI also assisted in identifying a concurrency issue and writing tests for it. 
However, I had to verify the suggestions—for instance, I corrected documentation, checked package versions, and ran the tests multiple times. 
One limitation is that the AI tends to overengineer solutions and generate generic documentation files; consequently, I cleaned up and tailored the content..

## Impact of AI on the Solution
The suggestions regarding the project structure were immensely helpful in getting off to a good start, resulting in code that is structured, clean, and easy to navigate.

## Personal Assessment and Modifications
The AI had no direct control over the code. The code was developed by me. 
read, ran, and changed everything that was suggested, and I made the final decisions on architecture and implementation—for example, rejecting the `IUnitOfWork` 
abstraction and placing the transaction logic in the repository instead.
