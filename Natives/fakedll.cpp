#include "fakedll.h"

// For std::strcmp
#include <cstring>

namespace
{
    DbCar items[3] = {
        {1, "Audi", "A4", 200000, 2023},
        {2, "BMW", "X5", 250000, 2020},
        {3, "Chevrolet", "Camaro", 300000, 2021}
    };

    int dataCount = sizeof(items) / sizeof(DbCar);

    struct User
    {
        int userId;
        const char* username;
        const char* password;
        const char* email;
        const char* role;
    };

    User users[] = {
        {13548472, "user1", "password1", "user1@example.com", "admin"},
        {27253840, "user2", "password2", "user2@example.com", "user"},
        {39362830, "user3", "password3", "user3@example.com", "user"}
    };
}

extern "C" BOOL APIENTRY Login(
    const char* username,
    const char* password,
    int* userId,
    const char** email,
    const char** role)
{
    // Reset output parameters.
    if (userId != nullptr)
    {
        *userId = 0;
    }
    if (email != nullptr)
    {
        *email = nullptr;
    }
    if (role != nullptr)
    {
        *role = nullptr;
    }

    if (username == nullptr ||
        password == nullptr ||
        userId == nullptr ||
        email == nullptr ||
        role == nullptr)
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
            *email = users[i].email;
            *role = users[i].role;
            return TRUE;
        }
    }

    // If credentials are invalid we return userId = 0.
    *userId = 0;
    return FALSE;
}

extern "C" const DbCar* APIENTRY GetDataFromDb()
{
    return items;
}

extern "C" int APIENTRY GetDataCount()
{
    return dataCount;
}

extern "C" const DbUser* APIENTRY GetUsers()
{
    // Create a static array of DbUser to hold the public user data.
    static DbUser publicUsers[sizeof(users) / sizeof(User)];

    // Insert data into array while ensuring null-termination of strings.
    for (int i = 0; i < sizeof(users) / sizeof(User); i++)
    {
        publicUsers[i].userId = users[i].userId;
        std::strncpy(publicUsers[i].username, users[i].username, sizeof(publicUsers[i].username) - 1);
        publicUsers[i].username[sizeof(publicUsers[i].username) - 1] = '\0';
        std::strncpy(publicUsers[i].email, users[i].email, sizeof(publicUsers[i].email) - 1);
        publicUsers[i].email[sizeof(publicUsers[i].email) - 1] = '\0';
    }


    return publicUsers;
}
