namespace ReMarket.Application.Common;

public abstract class AppException(string message) : Exception(message);

public class NotFoundException(string message) : AppException(message);

public class ConflictException(string message) : AppException(message);

public class BusinessRuleException(string message) : AppException(message);

public class ForbiddenException(string message) : AppException(message);
