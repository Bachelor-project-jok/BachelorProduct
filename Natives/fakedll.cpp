#include "fakedll.h"

// For std::strcmp
#include <cstring>
namespace
{
    DbItem items[3] = {
        {"Item1", 10, 87364537},
        {"Item2", 20, 83846292},
        {"Item3", 30, 94748202}
    };

    int dataCount = sizeof(items) / sizeof(DbItem);

    struct User
    {
        const char* username;
        const char* password;
        UserRole role;
        int userId;
    };
    User users[] = {
        {"user1", "password1", RoleAdmin, 13548472},
        {"user2", "password2", RoleUser, 27253840},
        {"user3", "password3", RoleGuest, 39362830}
    };
}

extern "C" BOOL APIENTRY Login(const char* username, const char* password, int* userId, UserRole* role)
{
    // reset Ouput parameters to 0
    if (userId != nullptr)
    {
        *userId = 0;
    }
    if (role != nullptr)
    {
        *role = RoleGuest;
    }

    if (username == nullptr || password == nullptr || userId == nullptr || role == nullptr)
    {
        SetLastError(ERROR_INVALID_PARAMETER);
        return FALSE;
    }

    //strcmp compares two strings
    for (int i = 0; i < sizeof(users) / sizeof(User); i++)
    {
        if (std::strcmp(users[i].username, username) == 0 &&
            std::strcmp(users[i].password, password) == 0)
        {
            *userId = users[i].userId;
            *role = users[i].role;
            return TRUE;
        }
    }

    *userId = 0;
    return FALSE;
}

extern "C" const DbItem* APIENTRY GetDataFromDb()
{
    return items;
}

extern "C" int APIENTRY GetDataCount()
{
    return dataCount;
}