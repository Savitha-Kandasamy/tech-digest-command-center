namespace TechDigest.Api.Models;

public record BlogPost(
    string Title,
    string Link,
    string Summary,
    string Author,
    DateTimeOffset Published
);
